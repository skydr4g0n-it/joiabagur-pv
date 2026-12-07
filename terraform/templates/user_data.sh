#!/bin/bash
set -euo pipefail

# ─── System packages ─────────────────────────────────────────────────────────
yum update -y
yum install -y docker nginx python3-pip

# ─── Docker ──────────────────────────────────────────────────────────────────
systemctl enable docker
systemctl start docker
usermod -aG docker ec2-user
# SSM Start Session logs in as ssm-user, not ec2-user — same Docker socket access.
if id ssm-user &>/dev/null; then
  usermod -aG docker ssm-user
fi

# ─── SSM Agent (pre-installed on AL2023, ensure it's running) ────────────────
systemctl enable amazon-ssm-agent
systemctl start amazon-ssm-agent

# ─── Certbot (Let's Encrypt) ─────────────────────────────────────────────────
# Pin certifi>=2026.10.19 (GHSA-6q48-6c7w-9gw2: emSign ECC Root CA - G3 removed)
pip3 install 'certifi>=2026.10.19' certbot certbot-nginx

# pip installs certbot to /usr/local/bin; cron PATH does not include it — use full path.
cat > /etc/cron.d/certbot-jpv << 'CRON_EOF'
0 3,15 * * * root PATH=/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin /usr/local/bin/certbot renew -q --deploy-hook "systemctl reload nginx" >> /var/log/certbot-cron.log 2>&1
CRON_EOF
chmod 644 /etc/cron.d/certbot-jpv

# ─── nginx (HTTP only — run certbot manually after DNS update) ───────────────
cat > /etc/nginx/conf.d/jpv.conf << 'NGINX_EOF'
server {
    listen 80;
    server_name ${domain_name};

    location / {
        proxy_pass         http://localhost:8080;
        proxy_set_header   Host              $host;
        proxy_set_header   X-Real-IP         $remote_addr;
        proxy_set_header   X-Forwarded-For   $proxy_add_x_forwarded_for;
        proxy_set_header   X-Forwarded-Proto $scheme;
        client_max_body_size 50M;
        proxy_read_timeout   120s;
    }
}
NGINX_EOF

systemctl enable nginx
systemctl start nginx

# ─── Deploy script (called by GitHub Actions via SSM send-command) ────────────
cat > /usr/local/bin/jpv-deploy.sh << 'DEPLOY_EOF'
#!/bin/bash
set -euo pipefail

# Usage:
#   Legacy (AiGateway__Enabled != true): jpv-deploy.sh <api_ecr_uri> <api_tag>
#   Dual container:                       jpv-deploy.sh <api_ecr_uri> <api_tag> <ai_ecr_uri> <ai_tag>

API_ECR_URI="$1"
API_TAG="$2"
AI_ECR_URI="$${3:-}"
AI_TAG="$${4:-}"
REGION="eu-west-3"
SSM_PREFIX="/jpv/prod"

get_secure() { aws ssm get-parameter --name "$SSM_PREFIX/$1" --with-decryption --region "$REGION" --query 'Parameter.Value' --output text; }
get_plain()  { aws ssm get-parameter --name "$SSM_PREFIX/$1" --region "$REGION" --query 'Parameter.Value' --output text; }

AI_ENABLED=$(get_plain "AiGateway__Enabled")

# Login to ECR (registry host is identical for api and ai repos in the same account/region)
aws ecr get-login-password --region "$REGION" | \
  docker login --username AWS --password-stdin "$${API_ECR_URI%%/*}"

docker pull "$API_ECR_URI:$API_TAG"

DB_CONN=$(get_secure "ConnectionStrings__DefaultConnection")
JWT_KEY=$(get_secure "Jwt__SecretKey")
JWT_ISSUER=$(get_plain "Jwt__Issuer")
JWT_AUDIENCE=$(get_plain "Jwt__Audience")
S3_BUCKET=$(get_plain "Aws__S3__BucketName")
S3_PRESIGNED=$(get_plain "Aws__S3__PresignedUrlExpirationMinutes")
CORS_ORIGIN=$(get_plain "Cors__AllowedOrigins__0")

if [ "$AI_ENABLED" != "true" ]; then
  docker stop jpv-api 2>/dev/null || true
  docker rm   jpv-api 2>/dev/null || true

  docker run -d \
    --name jpv-api \
    --restart unless-stopped \
    -p 8080:8080 \
    -e ASPNETCORE_ENVIRONMENT=Production \
    -e "ConnectionStrings__DefaultConnection=$DB_CONN" \
    -e "Jwt__SecretKey=$JWT_KEY" \
    -e "Jwt__Issuer=$JWT_ISSUER" \
    -e "Jwt__Audience=$JWT_AUDIENCE" \
    -e "FileStorage__Provider=s3" \
    -e "Aws__S3__BucketName=$S3_BUCKET" \
    -e "Aws__S3__PresignedUrlExpirationMinutes=$S3_PRESIGNED" \
    -e "Cors__AllowedOrigins__0=$CORS_ORIGIN" \
    -e "AWS_REGION=$REGION" \
    "$API_ECR_URI:$API_TAG"

  docker image prune -f
  echo "Deployment complete (legacy single container): $API_TAG"
  exit 0
fi

if [ -z "$AI_ECR_URI" ] || [ -z "$AI_TAG" ]; then
  echo "AiGateway__Enabled is true but AI image URI/tag were not provided."
  exit 1
fi

docker pull "$AI_ECR_URI:$AI_TAG"

docker network inspect jpv-net >/dev/null 2>&1 || docker network create jpv-net

AI_GW_SECRET=$(get_secure "AiGateway__JwtSecret")
AI_GW_BASE=$(get_plain "AiGateway__BaseUrl")
AI_STUB=$(get_plain "AI__STUB_MODE")
LLM_MODEL=$(get_plain "CATALOGENRICHMENT_LLM_MODEL")
LLM_KEY=""
if aws ssm get-parameter --name "$SSM_PREFIX/CATALOGENRICHMENT_LLM_API_KEY" --with-decryption --region "$REGION" >/dev/null 2>&1; then
  LLM_KEY=$(get_secure "CATALOGENRICHMENT_LLM_API_KEY")
fi

docker stop jpv-ai 2>/dev/null || true
docker rm   jpv-ai 2>/dev/null || true
docker stop jpv-api 2>/dev/null || true
docker rm   jpv-api 2>/dev/null || true

docker run -d \
  --name jpv-ai \
  --restart unless-stopped \
  --network jpv-net \
  --memory=512m \
  -e APP_ENV=production \
  -e "SERVICE_VERSION=$AI_TAG" \
  -e "JWT_SECRET=$AI_GW_SECRET" \
  -e "STUB_MODE=$AI_STUB" \
  -e "CATALOGENRICHMENT_LLM_MODEL=$LLM_MODEL" \
  $${LLM_KEY:+-e "CATALOGENRICHMENT_LLM_API_KEY=$LLM_KEY"} \
  "$AI_ECR_URI:$AI_TAG"

docker run -d \
  --name jpv-api \
  --restart unless-stopped \
  --network jpv-net \
  -p 8080:8080 \
  -e ASPNETCORE_ENVIRONMENT=Production \
  -e "ConnectionStrings__DefaultConnection=$DB_CONN" \
  -e "Jwt__SecretKey=$JWT_KEY" \
  -e "Jwt__Issuer=$JWT_ISSUER" \
  -e "Jwt__Audience=$JWT_AUDIENCE" \
  -e "FileStorage__Provider=s3" \
  -e "Aws__S3__BucketName=$S3_BUCKET" \
  -e "Aws__S3__PresignedUrlExpirationMinutes=$S3_PRESIGNED" \
  -e "Cors__AllowedOrigins__0=$CORS_ORIGIN" \
  -e "AWS_REGION=$REGION" \
  -e "AiGateway__Enabled=true" \
  -e "AiGateway__BaseUrl=$AI_GW_BASE" \
  -e "AiGateway__JwtSecret=$AI_GW_SECRET" \
  -e "AiGateway__EnrichTimeoutMs=120000" \
  "$API_ECR_URI:$API_TAG"

docker image prune -f

echo "Deployment complete (jpv-api + jpv-ai): api=$API_TAG ai=$AI_TAG"
DEPLOY_EOF

chmod +x /usr/local/bin/jpv-deploy.sh

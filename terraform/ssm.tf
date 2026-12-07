# ─── Mejora 2: SSM Parameter Store ──────────────────────────────────────────
# Replaces Secrets Manager (~$0.40/secret/month) with SSM SecureString
# parameters (~$0.05/parameter/month). The .NET app reads these as environment
# variables injected at container start time by the deploy script.
#
# Naming: /jpv/prod/<EnvVarName> where EnvVarName uses __ as : separator
# (standard ASP.NET Core convention for nested config via env vars).

locals {
  # Connection string built from RDS outputs so it stays in sync automatically.
  db_connection_string = "Host=${aws_db_instance.postgres.address};Port=5432;Database=jpv;Username=postgres;Password=${var.db_password};SSL Mode=Require"
}

resource "aws_ssm_parameter" "db_connection" {
  name        = "/jpv/prod/ConnectionStrings__DefaultConnection"
  description = "PostgreSQL connection string"
  type        = "SecureString"
  value       = local.db_connection_string

  tags = { Name = "jpv-db-connection" }
}

resource "aws_ssm_parameter" "jwt_secret_key" {
  name        = "/jpv/prod/Jwt__SecretKey"
  description = "JWT signing secret"
  type        = "SecureString"
  value       = var.jwt_secret_key

  tags = { Name = "jpv-jwt-secret" }
}

resource "aws_ssm_parameter" "jwt_issuer" {
  name  = "/jpv/prod/Jwt__Issuer"
  type  = "String"
  value = var.jwt_issuer
}

resource "aws_ssm_parameter" "jwt_audience" {
  name  = "/jpv/prod/Jwt__Audience"
  type  = "String"
  value = var.jwt_audience
}

resource "aws_ssm_parameter" "s3_bucket_name" {
  name  = "/jpv/prod/Aws__S3__BucketName"
  type  = "String"
  value = aws_s3_bucket.files.bucket
}

resource "aws_ssm_parameter" "s3_presigned_expiration" {
  name  = "/jpv/prod/Aws__S3__PresignedUrlExpirationMinutes"
  type  = "String"
  value = tostring(var.s3_presigned_url_expiration_minutes)
}

resource "aws_ssm_parameter" "cors_origin" {
  name        = "/jpv/prod/Cors__AllowedOrigins__0"
  description = "Primary allowed CORS origin"
  type        = "String"
  value       = "https://${var.domain_name}"
}

# ─── Catalog AI (slice B) ─────────────────────────────────────────────────────
# jpv-deploy.sh and jpv-ai read these when AiGateway__Enabled=true.
# Manual follow-up: set CATALOGENRICHMENT_LLM_API_KEY in the console before disabling STUB_MODE.

resource "aws_ssm_parameter" "ai_gateway_enabled" {
  name        = "/jpv/prod/AiGateway__Enabled"
  description = "Feature flag for outbound catalog enrichment (string true|false)"
  type        = "String"
  value       = var.ai_gateway_enabled
}

resource "aws_ssm_parameter" "ai_gateway_base_url" {
  name        = "/jpv/prod/AiGateway__BaseUrl"
  description = "Internal jpv-ai URL on Docker network jpv-net"
  type        = "String"
  value       = "http://jpv-ai:8000"
}

resource "aws_ssm_parameter" "ai_gateway_jwt_secret" {
  name        = "/jpv/prod/AiGateway__JwtSecret"
  description = "HS256 secret shared with jpv-ai JWT_SECRET"
  type        = "SecureString"
  value       = var.jwt_secret_key
}

resource "aws_ssm_parameter" "ai_stub_mode" {
  name        = "/jpv/prod/AI__STUB_MODE"
  description = "STUB_MODE on jpv-ai container"
  type        = "String"
  value       = var.ai_stub_mode
}

resource "aws_ssm_parameter" "catalog_enrichment_llm_model" {
  name  = "/jpv/prod/CATALOGENRICHMENT_LLM_MODEL"
  type  = "String"
  value = var.catalog_enrichment_llm_model
}

resource "aws_ssm_parameter" "catalog_enrichment_llm_api_key" {
  count = var.catalog_enrichment_llm_api_key != "" ? 1 : 0

  name        = "/jpv/prod/CATALOGENRICHMENT_LLM_API_KEY"
  description = "LiteLLM provider key for catalog enrichment"
  type        = "SecureString"
  value       = var.catalog_enrichment_llm_api_key
}

resource "aws_ssm_parameter" "ecr_ai_repository" {
  name        = "/jpv/prod/Ecr__AiRepository"
  description = "Optional reference URI for jpv-ai (documentation / tooling)"
  type        = "String"
  value       = aws_ecr_repository.ai.repository_url
}

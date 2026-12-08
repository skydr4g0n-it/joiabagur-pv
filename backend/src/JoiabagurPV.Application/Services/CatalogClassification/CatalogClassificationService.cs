using System.Data.Common;
using System.Text.Json;
using JoiabagurPV.Application.DTOs.CatalogClassification;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace JoiabagurPV.Application.Services.CatalogClassification;

/// <inheritdoc cref="ICatalogClassificationService"/>
public class CatalogClassificationService : ICatalogClassificationService
{
    private const string UniqueViolationSqlState = "23505";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly ICatalogVocabularySnapshotProvider _vocabulary;
    private readonly IRepository<Product> _products;
    private readonly IRepository<ProductCatalogClassification> _drafts;
    private readonly ICatalogClassificationComponentEnsurer _componentEnsurer;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CatalogClassificationService> _logger;

    public CatalogClassificationService(
        ICatalogVocabularySnapshotProvider vocabulary,
        IRepository<Product> products,
        IRepository<ProductCatalogClassification> drafts,
        ICatalogClassificationComponentEnsurer componentEnsurer,
        IUnitOfWork unitOfWork,
        ILogger<CatalogClassificationService> logger)
    {
        _vocabulary = vocabulary;
        _products = products;
        _drafts = drafts;
        _componentEnsurer = componentEnsurer;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    /// <inheritdoc/>
    public Task<AnalyzeClassificationBatchResponse> AnalyzeProductAsync(
        Guid productId,
        bool force = false,
        CancellationToken cancellationToken = default) =>
        AnalyzeBatchAsync(
            new AnalyzeClassificationBatchRequest { ProductIds = [productId], Force = force },
            cancellationToken);

    /// <inheritdoc/>
    public async Task<AnalyzeClassificationBatchResponse> AnalyzeBatchAsync(
        AnalyzeClassificationBatchRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var requested = request.ProductIds.Distinct().ToList();
        if (requested.Count > AnalyzeClassificationBatchRequest.MaxBatchSize)
        {
            throw new ArgumentException(
                $"At most {AnalyzeClassificationBatchRequest.MaxBatchSize} products per batch.",
                nameof(request));
        }

        var snapshot = await _vocabulary.GetSnapshotAsync(cancellationToken);

        var products = await _products.GetAll()
            .Include(product => product.Collection)
            .Where(product => requested.Contains(product.Id))
            .ToListAsync(cancellationToken);

        var existing = await _drafts.GetAll()
            .Where(draft => requested.Contains(draft.ProductId))
            .ToDictionaryAsync(draft => draft.ProductId, cancellationToken);

        var results = new List<AnalyzeClassificationProductResult>();
        var pendingProducts = new List<Product>();
        var hashes = new Dictionary<Guid, string>();

        foreach (var product in products)
        {
            var hash = ProductEnrichmentSourceHash.Compute(product, product.Collection?.Name);
            hashes[product.Id] = hash;

            if (!request.Force
                && existing.TryGetValue(product.Id, out var stored)
                && stored.SourceHash == hash)
            {
                results.Add(new AnalyzeClassificationProductResult(
                    product.Id,
                    stored.ReviewStatus.ToString()));
                continue;
            }

            pendingProducts.Add(product);
        }

        var skippedUnchanged = results.Count;

        if (pendingProducts.Count == 0)
        {
            _logger.LogInformation(
                "catalog_analyze_skipped_all {Requested} {SkippedUnchanged}",
                requested.Count,
                skippedUnchanged);

            return new AnalyzeClassificationBatchResponse(
                requested.Count,
                0,
                skippedUnchanged,
                0,
                0,
                results);
        }

        var analyzed = 0;
        var failed = 0;

        foreach (var product in pendingProducts)
        {
            var proposal = CatalogClassificationRuleEngine.Analyze(
                product.Name,
                product.Description,
                snapshot);

            try
            {
                var materialIds = await _componentEnsurer.EnsureLabelsAsync(
                    proposal.Materials,
                    ProductComponentKind.Material,
                    cancellationToken);
                var stoneIds = await _componentEnsurer.EnsureLabelsAsync(
                    proposal.Stones,
                    ProductComponentKind.Piedra,
                    cancellationToken);

                var chainId = await _componentEnsurer.EnsureOptionalLabelAsync(
                    proposal.ChainTerm,
                    ProductComponentKind.Cadena,
                    cancellationToken);
                var threadId = await _componentEnsurer.EnsureOptionalLabelAsync(
                    proposal.ThreadTerm,
                    ProductComponentKind.Hilo,
                    cancellationToken);

                var chainIds = chainId is null ? [] : new List<Guid> { chainId.Value };
                var threadIds = threadId is null ? [] : new List<Guid> { threadId.Value };

                var stored = existing.GetValueOrDefault(product.Id);
                var draft = Upsert(
                    stored,
                    product.Id,
                    hashes[product.Id],
                    proposal,
                    materialIds.Ids,
                    stoneIds.Ids,
                    chainIds,
                    threadIds);

                if (stored is null)
                {
                    await _drafts.AddAsync(draft);
                }
                else
                {
                    await _drafts.UpdateAsync(draft);
                }

                analyzed++;
                results.Add(new AnalyzeClassificationProductResult(
                    product.Id,
                    draft.ReviewStatus.ToString()));
            }
            catch (CatalogClassificationComponentEnsurer.EnsureFailedException exception)
            {
                failed++;
                _logger.LogWarning(
                    exception,
                    "catalog_analyze_failed {ProductId}",
                    product.Id);
                results.Add(new AnalyzeClassificationProductResult(product.Id, "failed"));
            }
        }

        var skippedConcurrent = await SaveToleratingConcurrentInsertsAsync();
        analyzed -= skippedConcurrent;
        failed += Math.Max(0, skippedConcurrent);

        _logger.LogInformation(
            "catalog_analyze_completed {Requested} {Analyzed} {SkippedUnchanged} {SkippedConcurrent} {Failed}",
            requested.Count,
            analyzed,
            skippedUnchanged,
            skippedConcurrent,
            failed);

        return new AnalyzeClassificationBatchResponse(
            requested.Count,
            analyzed,
            skippedUnchanged,
            skippedConcurrent,
            failed,
            results);
    }

    private async Task<int> SaveToleratingConcurrentInsertsAsync()
    {
        try
        {
            await _unitOfWork.SaveChangesAsync();
            return 0;
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception) && exception.Entries.Count > 0)
        {
            var lost = exception.Entries
                .Select(entry => entry.Entity)
                .OfType<ProductCatalogClassification>()
                .Select(draft => draft.ProductId)
                .ToList();

            foreach (var entry in exception.Entries)
            {
                entry.State = EntityState.Detached;
            }

            _logger.LogInformation(
                "catalog_analyze_lost_race {ProductIds}",
                string.Join(",", lost));

            await _unitOfWork.SaveChangesAsync();

            return lost.Count;
        }
    }

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is DbException { SqlState: UniqueViolationSqlState };

    private ProductCatalogClassification Upsert(
        ProductCatalogClassification? existing,
        Guid productId,
        string sourceHash,
        CatalogClassificationProposal proposal,
        IReadOnlyList<Guid> materialIds,
        IReadOnlyList<Guid> stoneIds,
        IReadOnlyList<Guid> chainIds,
        IReadOnlyList<Guid> threadIds)
    {
        var draft = existing ?? new ProductCatalogClassification
        {
            ProductId = productId,
            MaterialsJson = CatalogClassificationDraftIds.EmptyJson,
            StonesJson = CatalogClassificationDraftIds.EmptyJson,
            ChainComponentIdsJson = CatalogClassificationDraftIds.EmptyJson,
            ThreadComponentIdsJson = CatalogClassificationDraftIds.EmptyJson,
            ArosComponentIdsJson = CatalogClassificationDraftIds.EmptyJson,
            ProposedSnapshotJson = "{}",
            SourceHash = sourceHash,
        };

        draft.JewelryPieceTypeId = proposal.JewelryPieceTypeId;
        draft.MaterialsJson = CatalogClassificationDraftIds.Serialize(materialIds);
        draft.StonesJson = CatalogClassificationDraftIds.Serialize(stoneIds);
        draft.ChainComponentIdsJson = CatalogClassificationDraftIds.Serialize(chainIds);
        draft.ThreadComponentIdsJson = CatalogClassificationDraftIds.Serialize(threadIds);
        draft.ProposedSnapshotJson = Serialize(proposal);
        draft.SourceHash = sourceHash;
        draft.ReviewStatus = ProfileReviewStatus.Pending;
        draft.ReviewOrigin = ProfileReviewOrigin.AutoBulk;
        draft.ReviewedByUserId = null;
        draft.ReviewedAt = null;
        draft.ReviewDurationMs = null;

        if (existing is not null
            && (existing.ReviewedByUserId is not null || existing.ReviewedAt is not null))
        {
            _logger.LogInformation(
                "catalog_draft_review_reset {ProductId} {PreviousReviewer} {PreviousReviewedAt}",
                productId,
                existing.ReviewedByUserId,
                existing.ReviewedAt);
        }

        return draft;
    }

    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value, JsonOptions);
}
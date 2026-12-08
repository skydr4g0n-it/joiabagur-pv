using JoiabagurPV.Application.DTOs.CatalogClassification;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace JoiabagurPV.Application.Services.CatalogClassification;

/// <inheritdoc cref="ICatalogClassificationReviewService"/>
public class CatalogClassificationReviewService : ICatalogClassificationReviewService
{
    private readonly IRepository<ProductCatalogClassification> _drafts;
    private readonly IRepository<Product> _products;
    private readonly IRepository<JewelryPieceType> _pieceTypes;
    private readonly IProductComponentRepository _components;
    private readonly IProductComponentAssignmentRepository _assignments;
    private readonly ICatalogClassificationComponentEnsurer _componentEnsurer;
    private readonly CatalogClassificationAcceptPublisher _acceptPublisher;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CatalogClassificationReviewService> _logger;

    public CatalogClassificationReviewService(
        IRepository<ProductCatalogClassification> drafts,
        IRepository<Product> products,
        IRepository<JewelryPieceType> pieceTypes,
        IProductComponentRepository components,
        IProductComponentAssignmentRepository assignments,
        ICatalogClassificationComponentEnsurer componentEnsurer,
        CatalogClassificationAcceptPublisher acceptPublisher,
        IUnitOfWork unitOfWork,
        ILogger<CatalogClassificationReviewService> logger)
    {
        _drafts = drafts;
        _products = products;
        _pieceTypes = pieceTypes;
        _components = components;
        _assignments = assignments;
        _componentEnsurer = componentEnsurer;
        _acceptPublisher = acceptPublisher;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<CatalogClassificationQueueDto> GetQueueAsync(
        CatalogClassificationQueueRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = Math.Clamp(
            request.PageSize < 1 ? CatalogClassificationQueueRequest.MaxPageSize : request.PageSize,
            1,
            CatalogClassificationQueueRequest.MaxPageSize);

        var rows = await ReadWithProductsAsync(
            draft => draft.ReviewStatus == ProfileReviewStatus.Pending,
            cancellationToken);

        var ordered = rows
            .OrderBy(row => row.Draft.UpdatedAt)
            .ThenBy(row => row.Draft.ProductId)
            .ToList();

        var pieceTypeNames = await LoadPieceTypeDisplayNamesAsync(ordered, cancellationToken);
        var anyLegacy = false;

        foreach (var row in ordered)
        {
            if (await RewriteLegacyDraftAsync(row.Draft, cancellationToken))
            {
                anyLegacy = true;
            }
        }

        if (anyLegacy)
        {
            await _unitOfWork.SaveChangesAsync();
        }

        var items = new List<CatalogClassificationQueueItemDto>();
        foreach (var row in ordered.Skip((page - 1) * pageSize).Take(pageSize))
        {
            items.Add(await ToItemAsync(row.Draft, row.Product, pieceTypeNames, cancellationToken));
        }

        return new CatalogClassificationQueueDto
        {
            Items = items,
            TotalCount = ordered.Count,
            Page = page,
            PageSize = pageSize
        };
    }

    /// <inheritdoc/>
    public async Task<RecordCatalogClassificationReviewResponse> RecordReviewAsync(
        RecordCatalogClassificationReviewRequest request,
        Guid reviewerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.ReviewDurationMs is not > 0)
        {
            throw new ArgumentException(
                "Una revisión individual debe traer su duración medida (ReviewDurationMs > 0).",
                nameof(request));
        }

        var verdict = ParseVerdict(request.Verdict);

        var draft = await _drafts.GetAll()
            .FirstOrDefaultAsync(candidate => candidate.ProductId == request.ProductId, cancellationToken)
            ?? throw new ArgumentException(
                $"No existe un borrador de clasificación para el producto {request.ProductId}.",
                nameof(request));

        if (request.JewelryPieceTypeId is not null)
        {
            var pieceType = await _pieceTypes.GetAll()
                .FirstOrDefaultAsync(pt => pt.Id == request.JewelryPieceTypeId, cancellationToken);
            if (pieceType is null)
            {
                throw new ArgumentException(
                    "El tipo de pieza indicado no existe en el catálogo de referencia.",
                    nameof(request));
            }

            if (!CatalogClassificationSelectablePieceTypes.IsSelectable(pieceType.Code))
            {
                throw new ArgumentException(
                    "El tipo de pieza indicado no está en la lista seleccionable.",
                    nameof(request));
            }
        }

        await ValidateReviewIdsAsync(request, cancellationToken);

        var beforeCorrections = CountCorrections(draft, request);

        draft.JewelryPieceTypeId = request.JewelryPieceTypeId;
        draft.MaterialsJson = CatalogClassificationDraftIds.Serialize(request.MaterialIds);
        draft.StonesJson = CatalogClassificationDraftIds.Serialize(request.StoneIds);
        draft.ChainComponentIdsJson = CatalogClassificationDraftIds.Serialize(request.ChainIds);
        draft.ThreadComponentIdsJson = CatalogClassificationDraftIds.Serialize(request.ThreadIds);
        draft.ArosComponentIdsJson = CatalogClassificationDraftIds.Serialize(request.ArosIds);
        draft.ReviewStatus = verdict;
        draft.ReviewOrigin = ProfileReviewOrigin.Human;
        draft.ReviewedByUserId = reviewerId;
        draft.ReviewedAt = DateTime.UtcNow;
        draft.ReviewDurationMs = request.ReviewDurationMs;

        await _drafts.UpdateAsync(draft);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation(
            "catalog_review_recorded {ProductId} {ReviewerId} {Verdict} {CorrectedFields} {DurationMs}",
            draft.ProductId,
            reviewerId,
            verdict,
            beforeCorrections,
            draft.ReviewDurationMs);

        return new RecordCatalogClassificationReviewResponse
        {
            ProductId = draft.ProductId,
            ReviewStatus = verdict.ToString(),
            CorrectedFields = beforeCorrections,
            ReviewDurationMs = draft.ReviewDurationMs
        };
    }

    /// <inheritdoc/>
    public async Task<RejectedCatalogClassificationDto> GetRejectedAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var safePage = page < 1 ? 1 : page;
        var safePageSize = Math.Clamp(
            pageSize < 1 ? CatalogClassificationQueueRequest.MaxPageSize : pageSize,
            1,
            CatalogClassificationQueueRequest.MaxPageSize);

        var rows = await ReadWithProductsAsync(
            draft => draft.ReviewStatus == ProfileReviewStatus.Rejected,
            cancellationToken);

        var ordered = rows
            .OrderByDescending(row => row.Draft.UpdatedAt)
            .ThenBy(row => row.Draft.ProductId)
            .ToList();

        var pieceTypeNames = await LoadPieceTypeDisplayNamesAsync(ordered, cancellationToken);

        var items = new List<CatalogClassificationQueueItemDto>();
        foreach (var row in ordered.Skip((safePage - 1) * safePageSize).Take(safePageSize))
        {
            items.Add(await ToItemAsync(row.Draft, row.Product, pieceTypeNames, cancellationToken));
        }

        return new RejectedCatalogClassificationDto
        {
            Items = items,
            TotalCount = ordered.Count,
            Page = safePage,
            PageSize = safePageSize
        };
    }

    /// <inheritdoc/>
    public Task<AcceptCatalogClassificationResponse> AcceptAsync(
        AcceptCatalogClassificationRequest request,
        Guid reviewerId,
        CancellationToken cancellationToken = default) =>
        _acceptPublisher.PublishAsync(request, reviewerId, cancellationToken);

    /// <inheritdoc/>
    public async Task<RecordCatalogClassificationReviewResponse> RestoreRejectedAsync(
        RestoreRejectedCatalogClassificationRequest request,
        Guid reviewerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var draft = await _drafts.GetAll()
            .FirstOrDefaultAsync(candidate => candidate.ProductId == request.ProductId, cancellationToken)
            ?? throw new ArgumentException(
                $"No existe un borrador de clasificación para el producto {request.ProductId}.",
                nameof(request));

        if (draft.ReviewStatus != ProfileReviewStatus.Rejected)
        {
            throw new ArgumentException(
                "Solo se puede devolver a aprobado un borrador que esté rechazado.",
                nameof(request));
        }

        draft.ReviewStatus = ProfileReviewStatus.Approved;
        draft.ReviewOrigin = ProfileReviewOrigin.Human;
        draft.ReviewedByUserId = reviewerId;
        draft.ReviewedAt = DateTime.UtcNow;

        if (request.ReviewDurationMs is > 0)
        {
            draft.ReviewDurationMs = request.ReviewDurationMs;
        }

        await _drafts.UpdateAsync(draft);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation(
            "catalog_review_rejection_undone {ProductId} {ReviewerId}",
            draft.ProductId,
            reviewerId);

        return new RecordCatalogClassificationReviewResponse
        {
            ProductId = draft.ProductId,
            ReviewStatus = draft.ReviewStatus.ToString(),
            CorrectedFields = 0,
            ReviewDurationMs = draft.ReviewDurationMs
        };
    }

    private async Task ValidateReviewIdsAsync(
        RecordCatalogClassificationReviewRequest request,
        CancellationToken cancellationToken)
    {
        await ValidateIdListAsync(request.MaterialIds, ProductComponentKind.Material, cancellationToken);
        await ValidateIdListAsync(request.StoneIds, ProductComponentKind.Piedra, cancellationToken);
        await ValidateIdListAsync(request.ChainIds, ProductComponentKind.Cadena, cancellationToken);
        await ValidateIdListAsync(request.ThreadIds, ProductComponentKind.Hilo, cancellationToken);
        await ValidateIdListAsync(request.ArosIds, ProductComponentKind.Aros, cancellationToken);
    }

    private async Task ValidateIdListAsync(
        IReadOnlyList<Guid> ids,
        ProductComponentKind kind,
        CancellationToken cancellationToken)
    {
        foreach (var id in ids)
        {
            var component = await _components.GetByIdAsync(id)
                ?? throw new ArgumentException(
                    $"El componente {id} no existe.",
                    nameof(id));

            if (!component.IsActive)
            {
                throw new ArgumentException(
                    $"El componente «{component.Description}» no está activo.",
                    nameof(id));
            }

            if (component.Kind != kind)
            {
                throw new ArgumentException(
                    $"El componente «{component.Description}» no coincide con el tipo esperado.",
                    nameof(id));
            }
        }
    }

    private async Task<bool> RewriteLegacyDraftAsync(
        ProductCatalogClassification draft,
        CancellationToken cancellationToken)
    {
        var rewritten = false;

        if (CatalogClassificationDraftIds.ContainsLegacyLabels(draft.MaterialsJson))
        {
            var materials = await _componentEnsurer.RewriteLegacyLabelsAsync(
                draft.MaterialsJson,
                ProductComponentKind.Material,
                cancellationToken);
            draft.MaterialsJson = CatalogClassificationDraftIds.Serialize(materials.Ids);
            rewritten = true;
        }

        if (CatalogClassificationDraftIds.ContainsLegacyLabels(draft.StonesJson))
        {
            var stones = await _componentEnsurer.RewriteLegacyLabelsAsync(
                draft.StonesJson,
                ProductComponentKind.Piedra,
                cancellationToken);
            draft.StonesJson = CatalogClassificationDraftIds.Serialize(stones.Ids);
            rewritten = true;
        }

        if (CatalogClassificationDraftIds.ContainsLegacyLabels(draft.ChainComponentIdsJson))
        {
            var chains = await _componentEnsurer.RewriteLegacyLabelsAsync(
                draft.ChainComponentIdsJson,
                ProductComponentKind.Cadena,
                cancellationToken);
            draft.ChainComponentIdsJson = CatalogClassificationDraftIds.Serialize(chains.Ids);
            rewritten = true;
        }

        if (CatalogClassificationDraftIds.ContainsLegacyLabels(draft.ThreadComponentIdsJson))
        {
            var threads = await _componentEnsurer.RewriteLegacyLabelsAsync(
                draft.ThreadComponentIdsJson,
                ProductComponentKind.Hilo,
                cancellationToken);
            draft.ThreadComponentIdsJson = CatalogClassificationDraftIds.Serialize(threads.Ids);
            rewritten = true;
        }

        if (rewritten)
        {
            await _drafts.UpdateAsync(draft);
        }

        return rewritten;
    }

    private async Task<Dictionary<Guid, string>> LoadPieceTypeDisplayNamesAsync(
        List<DraftProductRow> rows,
        CancellationToken cancellationToken)
    {
        var ids = rows
            .Select(row => row.Draft.JewelryPieceTypeId)
            .Where(id => id is not null)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        if (ids.Count == 0)
        {
            return [];
        }

        return await _pieceTypes.GetAll()
            .Where(pt => ids.Contains(pt.Id))
            .ToDictionaryAsync(pt => pt.Id, pt => pt.DisplayName, cancellationToken);
    }

    private async Task<List<DraftProductRow>> ReadWithProductsAsync(
        System.Linq.Expressions.Expression<Func<ProductCatalogClassification, bool>> filter,
        CancellationToken cancellationToken)
    {
        var rows = await _drafts.GetAll()
            .Where(filter)
            .Join(
                _products.GetAll(),
                draft => draft.ProductId,
                product => product.Id,
                (draft, product) => new { Draft = draft, Product = product })
            .ToListAsync(cancellationToken);

        return [.. rows.Select(row => new DraftProductRow(row.Draft, row.Product))];
    }

    private async Task<CatalogClassificationQueueItemDto> ToItemAsync(
        ProductCatalogClassification draft,
        Product product,
        IReadOnlyDictionary<Guid, string> pieceTypeNames,
        CancellationToken cancellationToken)
    {
        string? pieceDisplay = null;
        if (draft.JewelryPieceTypeId is Guid pieceTypeId
            && pieceTypeNames.TryGetValue(pieceTypeId, out var display))
        {
            pieceDisplay = display;
        }

        var assignments = await _assignments.GetByProductIdAsync(product.Id);
        var allIds = CatalogClassificationDraftIds.Deserialize(draft.MaterialsJson)
            .Concat(CatalogClassificationDraftIds.Deserialize(draft.StonesJson))
            .Concat(CatalogClassificationDraftIds.Deserialize(draft.ChainComponentIdsJson))
            .Concat(CatalogClassificationDraftIds.Deserialize(draft.ThreadComponentIdsJson))
            .Concat(CatalogClassificationDraftIds.Deserialize(draft.ArosComponentIdsJson))
            .Concat(assignments.Select(a => a.ComponentId))
            .Distinct()
            .ToList();

        var masters = await _components.GetAll()
            .Where(c => allIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, cancellationToken);

        return new CatalogClassificationQueueItemDto
        {
            DraftId = draft.Id,
            ProductId = product.Id,
            Sku = product.SKU,
            Name = product.Name,
            Description = product.Description,
            HasDescription = !string.IsNullOrWhiteSpace(product.Description),
            JewelryPieceTypeId = draft.JewelryPieceTypeId,
            PieceTypeDisplayName = pieceDisplay,
            MaterialTags = CatalogClassificationReviewTagBuilder.BuildTags(
                ProductComponentKind.Material,
                CatalogClassificationDraftIds.Deserialize(draft.MaterialsJson),
                assignments,
                masters),
            StoneTags = CatalogClassificationReviewTagBuilder.BuildTags(
                ProductComponentKind.Piedra,
                CatalogClassificationDraftIds.Deserialize(draft.StonesJson),
                assignments,
                masters),
            ChainTags = CatalogClassificationReviewTagBuilder.BuildTags(
                ProductComponentKind.Cadena,
                CatalogClassificationDraftIds.Deserialize(draft.ChainComponentIdsJson),
                assignments,
                masters),
            ThreadTags = CatalogClassificationReviewTagBuilder.BuildTags(
                ProductComponentKind.Hilo,
                CatalogClassificationDraftIds.Deserialize(draft.ThreadComponentIdsJson),
                assignments,
                masters),
            ArosTags = CatalogClassificationReviewTagBuilder.BuildTags(
                ProductComponentKind.Aros,
                CatalogClassificationDraftIds.Deserialize(draft.ArosComponentIdsJson),
                assignments,
                masters),
            ProposedSnapshotJson = draft.ProposedSnapshotJson,
            ReviewStatus = draft.ReviewStatus.ToString(),
            ReviewOrigin = draft.ReviewOrigin.ToString()
        };
    }

    private sealed record DraftProductRow(ProductCatalogClassification Draft, Product Product);

    private static ProfileReviewStatus ParseVerdict(string verdict) =>
        verdict switch
        {
            "approved" => ProfileReviewStatus.Approved,
            "rejected" => ProfileReviewStatus.Rejected,
            _ => throw new ArgumentException(
                "El veredicto debe ser 'approved' o 'rejected'.",
                nameof(verdict))
        };

    private static int CountCorrections(
        ProductCatalogClassification draft,
        RecordCatalogClassificationReviewRequest request)
    {
        var count = 0;

        if (draft.JewelryPieceTypeId != request.JewelryPieceTypeId)
        {
            count++;
        }

        if (!SequenceEqual(
                CatalogClassificationDraftIds.Deserialize(draft.MaterialsJson),
                request.MaterialIds))
        {
            count++;
        }

        if (!SequenceEqual(
                CatalogClassificationDraftIds.Deserialize(draft.StonesJson),
                request.StoneIds))
        {
            count++;
        }

        if (!SequenceEqual(
                CatalogClassificationDraftIds.Deserialize(draft.ChainComponentIdsJson),
                request.ChainIds))
        {
            count++;
        }

        if (!SequenceEqual(
                CatalogClassificationDraftIds.Deserialize(draft.ThreadComponentIdsJson),
                request.ThreadIds))
        {
            count++;
        }

        if (!SequenceEqual(
                CatalogClassificationDraftIds.Deserialize(draft.ArosComponentIdsJson),
                request.ArosIds))
        {
            count++;
        }

        return count;
    }

    private static bool SequenceEqual(IReadOnlyList<Guid> left, IReadOnlyList<Guid> right) =>
        left.SequenceEqual(right);
}
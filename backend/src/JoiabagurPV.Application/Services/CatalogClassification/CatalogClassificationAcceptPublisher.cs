using JoiabagurPV.Application.DTOs.CatalogClassification;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace JoiabagurPV.Application.Services.CatalogClassification;

/// <summary>Publishes an approved classification draft onto the product and component assignments.</summary>
public sealed class CatalogClassificationAcceptPublisher
{
    private static readonly ProductComponentKind[] ClassificationKinds =
    [
        ProductComponentKind.Material,
        ProductComponentKind.Piedra,
        ProductComponentKind.Cadena,
        ProductComponentKind.Hilo,
    ];

    private readonly IRepository<ProductCatalogClassification> _drafts;
    private readonly IRepository<Product> _products;
    private readonly IRepository<JewelryPieceType> _pieceTypes;
    private readonly IProductComponentRepository _components;
    private readonly IProductComponentAssignmentRepository _assignments;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CatalogClassificationAcceptPublisher> _logger;

    public CatalogClassificationAcceptPublisher(
        IRepository<ProductCatalogClassification> drafts,
        IRepository<Product> products,
        IRepository<JewelryPieceType> pieceTypes,
        IProductComponentRepository components,
        IProductComponentAssignmentRepository assignments,
        IUnitOfWork unitOfWork,
        ILogger<CatalogClassificationAcceptPublisher> logger)
    {
        _drafts = drafts;
        _products = products;
        _pieceTypes = pieceTypes;
        _components = components;
        _assignments = assignments;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<AcceptCatalogClassificationResponse> PublishAsync(
        AcceptCatalogClassificationRequest request,
        Guid reviewerId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var draft = await _drafts.GetAll()
            .FirstOrDefaultAsync(candidate => candidate.ProductId == request.ProductId, cancellationToken)
            ?? throw new ArgumentException(
                $"No existe un borrador de clasificación para el producto {request.ProductId}.",
                nameof(request));

        if (draft.ReviewStatus == ProfileReviewStatus.Rejected)
        {
            throw new ArgumentException(
                "No se puede publicar un borrador rechazado.",
                nameof(request));
        }

        if (draft.ReviewStatus != ProfileReviewStatus.Approved)
        {
            throw new ArgumentException(
                "El borrador debe estar aprobado en revisión antes de publicar.",
                nameof(request));
        }

        if (draft.JewelryPieceTypeId is null)
        {
            throw new ArgumentException(
                "La aceptación requiere un tipo de pieza.",
                nameof(request));
        }

        var pieceType = await _pieceTypes.GetAll()
            .FirstAsync(pt => pt.Id == draft.JewelryPieceTypeId!.Value, cancellationToken);

        if (!CatalogClassificationSelectablePieceTypes.IsSelectable(pieceType.Code))
        {
            throw new ArgumentException(
                "El tipo de pieza indicado no está en la lista seleccionable.",
                nameof(request));
        }

        if (request.ChainIds.Count > 0 && !CatalogPieceTypeEligibility.AllowsChain(pieceType.Code))
        {
            throw new ArgumentException(
                $"El tipo de pieza «{pieceType.DisplayName}» no admite cadena.",
                nameof(request));
        }

        if (request.ThreadIds.Count > 0 && !CatalogPieceTypeEligibility.AllowsThread(pieceType.Code))
        {
            throw new ArgumentException(
                $"El tipo de pieza «{pieceType.DisplayName}» no admite hilo.",
                nameof(request));
        }

        await ValidateIdsAsync(request.MaterialIds, ProductComponentKind.Material, cancellationToken);
        await ValidateIdsAsync(request.StoneIds, ProductComponentKind.Piedra, cancellationToken);
        await ValidateIdsAsync(request.ChainIds, ProductComponentKind.Cadena, cancellationToken);
        await ValidateIdsAsync(request.ThreadIds, ProductComponentKind.Hilo, cancellationToken);

        var product = await _products.GetByIdAsync(request.ProductId)
            ?? throw new ArgumentException(
                $"El producto {request.ProductId} no existe.",
                nameof(request));

        var existingAssignments = await _assignments.GetByProductIdAsync(product.Id);

        var selectedByKind = new Dictionary<ProductComponentKind, HashSet<Guid>>
        {
            [ProductComponentKind.Material] = request.MaterialIds.ToHashSet(),
            [ProductComponentKind.Piedra] = request.StoneIds.ToHashSet(),
            [ProductComponentKind.Cadena] = request.ChainIds.ToHashSet(),
            [ProductComponentKind.Hilo] = request.ThreadIds.ToHashSet(),
        };

        var assignmentsRemoved = 0;
        var assignmentsAdded = 0;
        var removedAssignmentIds = new HashSet<Guid>();

        foreach (var assignment in existingAssignments)
        {
            var master = assignment.Component
                ?? throw new InvalidOperationException(
                    $"Assignment {assignment.Id} is missing its component.");

            if (master.Kind == ProductComponentKind.Otros
                || !ClassificationKinds.Contains(master.Kind))
            {
                continue;
            }

            if (!selectedByKind[master.Kind].Contains(assignment.ComponentId))
            {
                if (await _assignments.DeleteAsync(assignment.Id))
                {
                    assignmentsRemoved++;
                    removedAssignmentIds.Add(assignment.Id);
                }
            }
        }

        var remainingOrders = existingAssignments
            .Where(a => !removedAssignmentIds.Contains(a.Id))
            .Select(a => a.DisplayOrder)
            .DefaultIfEmpty(-1)
            .Max();

        var assignedIds = existingAssignments
            .Where(a => !removedAssignmentIds.Contains(a.Id))
            .Select(a => a.ComponentId)
            .ToHashSet();

        foreach (var (kind, ids) in selectedByKind)
        {
            foreach (var componentId in ids)
            {
                if (assignedIds.Contains(componentId))
                {
                    continue;
                }

                var master = await _components.GetByIdAsync(componentId)
                    ?? throw new ArgumentException(
                        $"El componente {componentId} no existe.",
                        nameof(componentId));
                remainingOrders++;
                var assignment = new ProductComponentAssignment
                {
                    ProductId = product.Id,
                    ComponentId = componentId,
                    Quantity = 1,
                    CostPrice = master.CostPrice ?? 0,
                    SalePrice = master.SalePrice ?? 0,
                    DisplayOrder = remainingOrders,
                };

                await _assignments.AddRangeAsync([assignment]);
                assignmentsAdded++;
                assignedIds.Add(componentId);
            }
        }

        product.JewelryPieceTypeId = draft.JewelryPieceTypeId;
        draft.ReviewOrigin = ProfileReviewOrigin.Human;
        draft.ReviewedByUserId = reviewerId;
        draft.ReviewedAt = DateTime.UtcNow;

        await _products.UpdateAsync(product);
        await _drafts.UpdateAsync(draft);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation(
            "catalog_classification_accepted {ProductId} {ReviewerId} {AssignmentsAdded} {AssignmentsRemoved}",
            product.Id,
            reviewerId,
            assignmentsAdded,
            assignmentsRemoved);

        return new AcceptCatalogClassificationResponse
        {
            ProductId = product.Id,
            JewelryPieceTypeId = product.JewelryPieceTypeId,
            AssignmentsAdded = assignmentsAdded,
            AssignmentsRemoved = assignmentsRemoved,
        };
    }

    private async Task ValidateIdsAsync(
        IReadOnlyList<Guid> ids,
        ProductComponentKind expectedKind,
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

            if (component.Kind != expectedKind)
            {
                throw new ArgumentException(
                    $"El componente «{component.Description}» no coincide con el tipo esperado.",
                    nameof(id));
            }
        }
    }

}
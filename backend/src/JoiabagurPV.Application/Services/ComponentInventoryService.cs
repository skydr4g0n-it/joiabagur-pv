using JoiabagurPV.Application.DTOs.Components;
using JoiabagurPV.Application.DTOs.Products;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace JoiabagurPV.Application.Services;

public class ComponentInventoryService : IComponentInventoryService
{
    private const int MaxPageSize = 50;

    private readonly IComponentInventoryRepository _inventoryRepository;
    private readonly IProductComponentRepository _componentRepository;
    private readonly IProductComponentAssignmentRepository _assignmentRepository;
    private readonly IProductRepository _productRepository;
    private readonly IUserPointOfSaleRepository _userPointOfSaleRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ComponentInventoryService(
        IComponentInventoryRepository inventoryRepository,
        IProductComponentRepository componentRepository,
        IProductComponentAssignmentRepository assignmentRepository,
        IProductRepository productRepository,
        IUserPointOfSaleRepository userPointOfSaleRepository,
        IUnitOfWork unitOfWork)
    {
        _inventoryRepository = inventoryRepository;
        _componentRepository = componentRepository;
        _assignmentRepository = assignmentRepository;
        _productRepository = productRepository;
        _userPointOfSaleRepository = userPointOfSaleRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<ComponentInventoryRowDto> AssignAsync(
        AssignComponentInventoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var component = await _componentRepository.GetByIdAsync(request.ComponentId)
            ?? throw new KeyNotFoundException("Componente no encontrado.");

        if (!component.IsActive)
        {
            throw new ArgumentException("El componente no está activo.");
        }

        if (!FindingAssociation.IsFindingKind(component.Kind))
        {
            throw new ArgumentException("Solo se puede asignar stock de Hilo, Cadena o Aros.");
        }

        var existing = await _inventoryRepository.FindAsync(request.ComponentId, request.PointOfSaleId, cancellationToken);
        if (existing is { IsActive: true })
        {
            throw new ArgumentException("El componente ya está asignado a este punto de venta.");
        }

        if (existing != null)
        {
            existing.IsActive = true;
            await _inventoryRepository.UpdateAsync(existing);
            await _unitOfWork.SaveChangesAsync();
            existing.Component = component;
            return MapRow(existing);
        }

        var row = new ComponentInventory
        {
            ComponentId = request.ComponentId,
            PointOfSaleId = request.PointOfSaleId,
            Quantity = 0,
            IsActive = true,
            Component = component
        };
        await _inventoryRepository.AddAsync(row);
        await _unitOfWork.SaveChangesAsync();
        return MapRow(row);
    }

    public async Task UnassignAsync(Guid inventoryId, CancellationToken cancellationToken = default)
    {
        var row = await _inventoryRepository.GetByIdAsync(inventoryId)
            ?? throw new KeyNotFoundException("Stock de componente no encontrado.");

        if (row.Quantity > 0)
        {
            throw new ArgumentException("No se puede desasignar un componente con cantidad mayor que 0.");
        }

        row.IsActive = false;
        await _inventoryRepository.UpdateAsync(row);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<PaginatedResultDto<ComponentInventoryRowDto>> ListAsync(
        Guid pointOfSaleId,
        int page,
        int pageSize,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        await EnsureReadAccessAsync(pointOfSaleId, userId, isAdmin, cancellationToken);
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var (items, total) = await _inventoryRepository.ListByPointOfSaleAsync(pointOfSaleId, page, pageSize, cancellationToken);
        return PaginatedResultDto<ComponentInventoryRowDto>.Create(items.Select(MapRow).ToList(), total, page, pageSize);
    }

    public async Task AdjustAsync(AdjustComponentInventoryRequest request, Guid userId, CancellationToken cancellationToken = default)
    {
        var reason = request.Reason?.Trim() ?? string.Empty;
        if (reason.Length is < 1 or > 500)
        {
            throw new ArgumentException("El motivo debe tener entre 1 y 500 caracteres.");
        }

        var lines = request.Lines.Where(l => l.Delta != 0).ToList();
        if (lines.Count == 0)
        {
            return;
        }

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var rows = new List<(ComponentInventory Row, int Delta)>();
            foreach (var line in lines)
            {
                var row = await _inventoryRepository.GetByIdAsync(line.ComponentInventoryId)
                    ?? throw new KeyNotFoundException("Stock de componente no encontrado.");

                if (row.PointOfSaleId != request.PointOfSaleId || !row.IsActive)
                {
                    throw new ArgumentException("El stock de componente no pertenece a este punto de venta.");
                }

                if (row.Quantity + line.Delta < 0)
                {
                    throw new ArgumentException("La cantidad resultante no puede ser negativa.");
                }

                rows.Add((row, line.Delta));
            }

            var now = DateTime.UtcNow;
            foreach (var (row, delta) in rows)
            {
                var before = row.Quantity;
                var after = before + delta;
                row.Quantity = after;
                await _inventoryRepository.UpdateAsync(row);
                await _inventoryRepository.AddMovementAsync(new ComponentInventoryMovement
                {
                    ComponentInventoryId = row.Id,
                    MovementType = MovementType.Adjustment,
                    QuantityChange = delta,
                    QuantityBefore = before,
                    QuantityAfter = after,
                    Reason = reason,
                    UserId = userId,
                    MovementDate = now
                }, cancellationToken);
            }

            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }

    public async Task<PaginatedResultDto<ComponentInventoryMovementDto>> ListMovementsAsync(
        Guid pointOfSaleId,
        DateTime? from,
        DateTime? to,
        int page,
        int pageSize,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        await EnsureReadAccessAsync(pointOfSaleId, userId, isAdmin, cancellationToken);
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var windowFrom = from ?? DateTime.UtcNow.AddDays(-30);
        var items = await _inventoryRepository.ListMovementsAsync(pointOfSaleId, windowFrom, to, page, pageSize, cancellationToken);
        var total = await _inventoryRepository.CountMovementsAsync(pointOfSaleId, windowFrom, to, cancellationToken);

        return PaginatedResultDto<ComponentInventoryMovementDto>.Create(
            items.Select(MapMovement).ToList(),
            total,
            page,
            pageSize);
    }

    public async Task<SaleComponentPlan> PlanSaleAsync(
        Product product,
        PointOfSale pointOfSale,
        Guid? componentId,
        bool declinedFinding,
        decimal? explicitPrice,
        CancellationToken cancellationToken = default)
    {
        var loaded = await _productRepository.GetWithPhotosAsync(product.Id) ?? product;
        var pieceCode = loaded.JewelryPieceType?.Code;
        var assignments = await _assignmentRepository.GetByProductIdAsync(product.Id);
        var kind = FindingAssociation.KindForPiece(pieceCode);
        var defaultAssignment = assignments.FirstOrDefault(a => a.IsDefault && a.Component != null && kind != null && a.Component.Kind == kind);
        var defaultSale = defaultAssignment?.Component?.SalePrice;

        Guid? storedComponentId = null;
        decimal? selectedSale = null;
        var decrement = false;
        var selectionOn = pointOfSale.AllowComponentSelection;

        if (!selectionOn)
        {
            var (finding, error) = FindingAssociation.Resolve(product.Name, pieceCode, assignments);
            if (error != null)
            {
                throw new ArgumentException(error);
            }

            if (finding?.Component != null)
            {
                storedComponentId = finding.ComponentId;
                decrement = true;
            }
        }
        else if (componentId.HasValue)
        {
            if (kind == null)
            {
                throw new ArgumentException("El componente no corresponde al tipo de pieza.");
            }

            var component = await _componentRepository.GetByIdAsync(componentId.Value)
                ?? throw new ArgumentException("Componente no encontrado.");

            if (!component.IsActive || component.Kind != kind)
            {
                throw new ArgumentException("El componente no corresponde al tipo de pieza.");
            }

            var assigned = assignments.Any(a => a.ComponentId == component.Id);
            if (!assigned)
            {
                throw new ArgumentException("El componente no está asignado al producto.");
            }

            storedComponentId = component.Id;
            selectedSale = component.SalePrice;
            decrement = true;
        }

        var declined = selectionOn && !componentId.HasValue && declinedFinding;
        SaleComponentPrice.Resolution price;
        try
        {
            price = SaleComponentPrice.Resolve(
                product.Price,
                defaultSale,
                selectedSale,
                declined,
                selectionOn && (componentId.HasValue || declinedFinding),
                explicitPrice,
                pointOfSale.AllowManualPriceEdit);
        }
        catch (ArgumentException)
        {
            throw;
        }

        decimal? storedDelta = storedComponentId == null && price.Delta == 0m ? null : price.Delta;

        return new SaleComponentPlan
        {
            Price = price.Price,
            PriceWasOverridden = price.PriceWasOverridden,
            OriginalProductPrice = price.OriginalProductPrice,
            ComponentId = storedComponentId,
            ComponentPriceDelta = storedDelta,
            DecrementComponent = decrement
        };
    }

    public async Task<string?> DecrementForSaleAsync(
        Guid componentId,
        Guid pointOfSaleId,
        Guid saleId,
        int quantity,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var row = await _inventoryRepository.LockAsync(componentId, pointOfSaleId, cancellationToken);
        var description = row?.Component?.Description;
        if (string.IsNullOrEmpty(description))
        {
            var component = await _componentRepository.GetByIdAsync(componentId);
            description = component?.Description ?? "componente";
        }

        var available = row is { IsActive: true } ? row.Quantity : 0;
        if (row == null || !row.IsActive || available < quantity)
        {
            return $"Stock insuficiente de '{description}'. Disponible: {available}, Solicitado: {quantity}.";
        }

        var before = row.Quantity;
        var after = before - quantity;
        row.Quantity = after;
        await _inventoryRepository.UpdateAsync(row);
        await _inventoryRepository.AddMovementAsync(new ComponentInventoryMovement
        {
            ComponentInventoryId = row.Id,
            MovementType = MovementType.Sale,
            QuantityChange = -quantity,
            QuantityBefore = before,
            QuantityAfter = after,
            UserId = userId,
            SaleId = saleId,
            MovementDate = DateTime.UtcNow
        }, cancellationToken);
        await _unitOfWork.SaveChangesAsync();
        return null;
    }

    public async Task RestoreForReturnAsync(
        Guid componentId,
        Guid pointOfSaleId,
        Guid returnId,
        int quantity,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var row = await _inventoryRepository.LockAsync(componentId, pointOfSaleId, cancellationToken);
        if (row == null)
        {
            row = new ComponentInventory
            {
                ComponentId = componentId,
                PointOfSaleId = pointOfSaleId,
                Quantity = 0,
                IsActive = true
            };
            await _inventoryRepository.AddAsync(row);
            await _unitOfWork.SaveChangesAsync();
        }
        else if (!row.IsActive)
        {
            row.IsActive = true;
        }

        var before = row.Quantity;
        var after = before + quantity;
        row.Quantity = after;
        await _inventoryRepository.UpdateAsync(row);
        await _inventoryRepository.AddMovementAsync(new ComponentInventoryMovement
        {
            ComponentInventoryId = row.Id,
            MovementType = MovementType.Return,
            QuantityChange = quantity,
            QuantityBefore = before,
            QuantityAfter = after,
            UserId = userId,
            ReturnId = returnId,
            MovementDate = DateTime.UtcNow
        }, cancellationToken);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<string?> TransferWithProductsAsync(
        IReadOnlyList<ProductTransferComponentLine> lines,
        Guid originPointOfSaleId,
        Guid destinationPointOfSaleId,
        Guid transferId,
        Guid userId,
        string originReason,
        string destinationReason,
        CancellationToken cancellationToken = default)
    {
        var needed = new Dictionary<Guid, (string Name, int Quantity, string? SingleProductName)>();

        foreach (var line in lines)
        {
            var product = await _productRepository.GetWithPhotosAsync(line.ProductId);
            if (product == null)
            {
                return $"Producto '{line.ProductName}' no encontrado.";
            }

            var assignments = await _assignmentRepository.GetByProductIdAsync(line.ProductId);
            var (finding, error) = FindingAssociation.Resolve(product.Name, product.JewelryPieceType?.Code, assignments);
            if (error != null)
            {
                return error;
            }

            if (finding?.Component == null)
            {
                continue;
            }

            if (needed.TryGetValue(finding.ComponentId, out var current))
            {
                needed[finding.ComponentId] = (current.Name, current.Quantity + line.Quantity, null);
            }
            else
            {
                needed[finding.ComponentId] = (finding.Component.Description, line.Quantity, product.Name);
            }
        }

        var locked = new Dictionary<Guid, ComponentInventory?>();
        foreach (var (componentId, info) in needed)
        {
            var origin = await _inventoryRepository.LockAsync(componentId, originPointOfSaleId, cancellationToken);
            locked[componentId] = origin;
            var available = origin is { IsActive: true } ? origin.Quantity : 0;
            if (available < info.Quantity)
            {
                if (info.SingleProductName == null)
                {
                    return $"No hay stock suficiente de '{info.Name}'. Disponible: {available}, Solicitado: {info.Quantity}.";
                }

                return $"No hay stock suficiente de '{info.Name}' para trasladar '{info.SingleProductName}'. Disponible: {available}, Solicitado: {info.Quantity}.";
            }
        }

        var now = DateTime.UtcNow;
        foreach (var (componentId, info) in needed)
        {
            var origin = locked[componentId]!;
            var beforeOrigin = origin.Quantity;
            origin.Quantity = beforeOrigin - info.Quantity;
            await _inventoryRepository.UpdateAsync(origin);

            var destination = await _inventoryRepository.LockAsync(componentId, destinationPointOfSaleId, cancellationToken);
            int beforeDestination;
            if (destination == null)
            {
                destination = new ComponentInventory
                {
                    ComponentId = componentId,
                    PointOfSaleId = destinationPointOfSaleId,
                    Quantity = info.Quantity,
                    IsActive = true
                };
                beforeDestination = 0;
                await _inventoryRepository.AddAsync(destination);
                await _unitOfWork.SaveChangesAsync();
            }
            else
            {
                if (!destination.IsActive)
                {
                    destination.IsActive = true;
                }

                beforeDestination = destination.Quantity;
                destination.Quantity += info.Quantity;
                await _inventoryRepository.UpdateAsync(destination);
            }

            await _inventoryRepository.AddMovementAsync(new ComponentInventoryMovement
            {
                ComponentInventoryId = origin.Id,
                MovementType = MovementType.Transfer,
                QuantityChange = -info.Quantity,
                QuantityBefore = beforeOrigin,
                QuantityAfter = origin.Quantity,
                Reason = originReason,
                UserId = userId,
                TransferId = transferId,
                MovementDate = now
            }, cancellationToken);

            await _inventoryRepository.AddMovementAsync(new ComponentInventoryMovement
            {
                ComponentInventoryId = destination.Id,
                MovementType = MovementType.Transfer,
                QuantityChange = info.Quantity,
                QuantityBefore = beforeDestination,
                QuantityAfter = destination.Quantity,
                Reason = destinationReason,
                UserId = userId,
                TransferId = transferId,
                MovementDate = now
            }, cancellationToken);
        }

        if (needed.Count > 0)
        {
            await _unitOfWork.SaveChangesAsync();
        }

        return null;
    }

    private async Task EnsureReadAccessAsync(Guid pointOfSaleId, Guid userId, bool isAdmin, CancellationToken cancellationToken)
    {
        if (isAdmin)
        {
            return;
        }

        var assignment = await _userPointOfSaleRepository.GetAssignmentAsync(userId, pointOfSaleId);
        if (assignment == null || !assignment.IsActive)
        {
            throw new UnauthorizedAccessException("El operador no está asignado a este punto de venta.");
        }
    }

    private static ComponentInventoryRowDto MapRow(ComponentInventory row) => new()
    {
        Id = row.Id,
        ComponentId = row.ComponentId,
        PointOfSaleId = row.PointOfSaleId,
        Description = row.Component?.Description ?? string.Empty,
        Kind = row.Component?.Kind ?? ProductComponentKind.Otros,
        Quantity = row.Quantity,
        IsActive = row.IsActive,
        MasterSalePrice = row.Component?.SalePrice
    };

    private static ComponentInventoryMovementDto MapMovement(ComponentInventoryMovement movement) => new()
    {
        Id = movement.Id,
        ComponentInventoryId = movement.ComponentInventoryId,
        ComponentId = movement.ComponentInventory?.ComponentId ?? Guid.Empty,
        Description = movement.ComponentInventory?.Component?.Description ?? string.Empty,
        MovementType = movement.MovementType,
        QuantityChange = movement.QuantityChange,
        QuantityBefore = movement.QuantityBefore,
        QuantityAfter = movement.QuantityAfter,
        Reason = movement.Reason,
        SaleId = movement.SaleId,
        ReturnId = movement.ReturnId,
        TransferId = movement.TransferId,
        MovementDate = movement.MovementDate
    };
}

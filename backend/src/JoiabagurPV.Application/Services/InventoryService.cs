using JoiabagurPV.Application.DTOs.Components;
using JoiabagurPV.Application.DTOs.Inventory;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Exceptions;
using JoiabagurPV.Domain.Interfaces.Repositories;
using Microsoft.Extensions.Logging;

namespace JoiabagurPV.Application.Services;

/// <summary>
/// Service for inventory management operations.
/// </summary>
public class InventoryService : IInventoryService
{
    private readonly IInventoryRepository _inventoryRepository;
    private readonly IInventoryMovementRepository _movementRepository;
    private readonly IProductRepository _productRepository;
    private readonly IPointOfSaleRepository _pointOfSaleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<InventoryService> _logger;
    private readonly IComponentInventoryService _componentInventoryService;

    private const int MaxPageSize = 100;
    private const int MaxTransferPageSize = 50;
    private const int MaxReasonLength = 500;

    public InventoryService(
        IInventoryRepository inventoryRepository,
        IInventoryMovementRepository movementRepository,
        IProductRepository productRepository,
        IPointOfSaleRepository pointOfSaleRepository,
        IUnitOfWork unitOfWork,
        ILogger<InventoryService> logger,
        IComponentInventoryService componentInventoryService)
    {
        _inventoryRepository = inventoryRepository;
        _movementRepository = movementRepository;
        _productRepository = productRepository;
        _pointOfSaleRepository = pointOfSaleRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
        _componentInventoryService = componentInventoryService;
    }

    #region Assignment Operations

    /// <inheritdoc/>
    public async Task<AssignmentResult> AssignProductAsync(AssignProductRequest request)
    {
        // Validate product exists and is active
        var product = await _productRepository.GetByIdAsync(request.ProductId);
        if (product == null)
        {
            return new AssignmentResult
            {
                Success = false,
                ErrorMessage = $"Producto con ID '{request.ProductId}' no encontrado."
            };
        }

        if (!product.IsActive)
        {
            return new AssignmentResult
            {
                Success = false,
                ErrorMessage = $"No se puede asignar un producto inactivo."
            };
        }

        // Validate point of sale exists and is active
        var pointOfSale = await _pointOfSaleRepository.GetByIdAsync(request.PointOfSaleId);
        if (pointOfSale == null)
        {
            return new AssignmentResult
            {
                Success = false,
                ErrorMessage = $"Punto de venta con ID '{request.PointOfSaleId}' no encontrado."
            };
        }

        if (!pointOfSale.IsActive)
        {
            return new AssignmentResult
            {
                Success = false,
                ErrorMessage = $"No se puede asignar a un punto de venta inactivo."
            };
        }

        // Check if assignment already exists
        var existingInventory = await _inventoryRepository.FindByProductAndPointOfSaleAsync(
            request.ProductId, request.PointOfSaleId);

        if (existingInventory != null)
        {
            if (existingInventory.IsActive)
            {
                return new AssignmentResult
                {
                    Success = false,
                    ErrorMessage = "El producto ya está asignado a este punto de venta."
                };
            }

            // Reactivate previously unassigned product (preserve quantity per design decision)
            existingInventory.IsActive = true;
            existingInventory.LastUpdatedAt = DateTime.UtcNow;

            await _inventoryRepository.UpdateAsync(existingInventory);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation(
                "Product {ProductId} reactivated at POS {PointOfSaleId} with quantity {Quantity}",
                request.ProductId, request.PointOfSaleId, existingInventory.Quantity);

            return new AssignmentResult
            {
                Success = true,
                Inventory = MapToDto(existingInventory, product, pointOfSale),
                WasReactivated = true
            };
        }

        // Create new inventory assignment
        var inventory = new Inventory
        {
            ProductId = request.ProductId,
            PointOfSaleId = request.PointOfSaleId,
            Quantity = 0,
            IsActive = true,
            LastUpdatedAt = DateTime.UtcNow
        };

        await _inventoryRepository.AddAsync(inventory);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation(
            "Product {ProductId} assigned to POS {PointOfSaleId}",
            request.ProductId, request.PointOfSaleId);

        return new AssignmentResult
        {
            Success = true,
            Inventory = MapToDto(inventory, product, pointOfSale)
        };
    }

    /// <inheritdoc/>
    public async Task<BulkAssignmentResult> AssignProductsAsync(BulkAssignProductsRequest request)
    {
        var result = new BulkAssignmentResult();

        // Validate point of sale exists and is active
        var pointOfSale = await _pointOfSaleRepository.GetByIdAsync(request.PointOfSaleId);
        if (pointOfSale == null)
        {
            return new BulkAssignmentResult
            {
                Success = false,
                Message = $"Punto de venta con ID '{request.PointOfSaleId}' no encontrado."
            };
        }

        if (!pointOfSale.IsActive)
        {
            return new BulkAssignmentResult
            {
                Success = false,
                Message = $"No se puede asignar a un punto de venta inactivo."
            };
        }

        await _unitOfWork.BeginTransactionAsync();

        try
        {
            foreach (var productId in request.ProductIds)
            {
                var assignResult = await AssignProductAsync(new AssignProductRequest
                {
                    ProductId = productId,
                    PointOfSaleId = request.PointOfSaleId
                });

                if (assignResult.Success)
                {
                    if (assignResult.WasReactivated)
                    {
                        result.ReactivatedCount++;
                    }
                    else
                    {
                        result.AssignedCount++;
                    }

                    if (assignResult.Inventory != null)
                    {
                        result.Inventories.Add(assignResult.Inventory);
                    }
                }
                else if (assignResult.ErrorMessage?.Contains("ya está asignado") == true)
                {
                    result.SkippedCount++;
                }
                else
                {
                    result.FailedCount++;
                    result.Errors.Add(new AssignmentError
                    {
                        ProductId = productId,
                        Message = assignResult.ErrorMessage ?? "Error desconocido"
                    });
                }
            }

            await _unitOfWork.CommitTransactionAsync();

            result.Success = result.FailedCount == 0;
            result.Message = $"Asignación completada: {result.AssignedCount} asignados, " +
                           $"{result.ReactivatedCount} reactivados, {result.SkippedCount} omitidos, " +
                           $"{result.FailedCount} fallidos.";

            _logger.LogInformation(
                "Bulk assignment to POS {PointOfSaleId}: {Assigned} assigned, {Reactivated} reactivated, {Skipped} skipped, {Failed} failed",
                request.PointOfSaleId, result.AssignedCount, result.ReactivatedCount, result.SkippedCount, result.FailedCount);
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync();
            _logger.LogError(ex, "Error during bulk assignment, transaction rolled back");
            throw;
        }

        return result;
    }

    /// <inheritdoc/>
    public async Task<AssignmentResult> UnassignProductAsync(UnassignProductRequest request)
    {
        var inventory = await _inventoryRepository.FindByProductAndPointOfSaleAsync(
            request.ProductId, request.PointOfSaleId);

        if (inventory == null || !inventory.IsActive)
        {
            return new AssignmentResult
            {
                Success = false,
                ErrorMessage = "El producto no está asignado a este punto de venta."
            };
        }

        // Validate quantity is 0 before unassignment
        if (inventory.Quantity > 0)
        {
            return new AssignmentResult
            {
                Success = false,
                ErrorMessage = $"No se puede desasignar un producto con stock ({inventory.Quantity} unidades). " +
                             "Primero ajuste el stock a 0."
            };
        }

        // Soft delete
        inventory.IsActive = false;
        inventory.LastUpdatedAt = DateTime.UtcNow;

        await _inventoryRepository.UpdateAsync(inventory);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation(
            "Product {ProductId} unassigned from POS {PointOfSaleId}",
            request.ProductId, request.PointOfSaleId);

        return new AssignmentResult
        {
            Success = true,
            Inventory = MapToDto(inventory, inventory.Product, inventory.PointOfSale)
        };
    }

    /// <inheritdoc/>
    public async Task<PaginatedInventoryResult> GetAssignedProductsAsync(Guid pointOfSaleId, int page = 1, int pageSize = 50)
    {
        page = Math.Max(1, page);
        pageSize = Math.Min(Math.Max(1, pageSize), MaxPageSize);

        var inventories = await _inventoryRepository.FindByPointOfSaleAsync(pointOfSaleId, activeOnly: true);

        var totalCount = inventories.Count;
        var pagedItems = inventories
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(i => MapToDto(i, i.Product, i.PointOfSale))
            .ToList();

        return new PaginatedInventoryResult
        {
            Items = pagedItems,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    #endregion

    #region Stock Query Operations

    /// <inheritdoc/>
    public async Task<PaginatedInventoryResult> GetStockByPointOfSaleAsync(Guid pointOfSaleId, int page = 1, int pageSize = 50)
    {
        // Same as GetAssignedProductsAsync for now
        return await GetAssignedProductsAsync(pointOfSaleId, page, pageSize);
    }

    /// <inheritdoc/>
    public async Task<PaginatedCentralizedStockResult> GetCentralizedStockAsync(int page = 1, int pageSize = 50)
    {
        page = Math.Max(1, page);
        pageSize = Math.Min(Math.Max(1, pageSize), MaxPageSize);

        // Get all active products with their inventory
        var products = await _productRepository.GetAllAsync(includeInactive: false);
        var productIds = products.Select(p => p.Id).ToList();
        
        // Get all inventory for these products
        var allInventories = new List<Inventory>();
        foreach (var productId in productIds)
        {
            var productInventories = await _inventoryRepository.FindByProductAsync(productId, activeOnly: true);
            allInventories.AddRange(productInventories);
        }

        // Group by product
        var groupedByProduct = allInventories
            .GroupBy(i => i.ProductId)
            .Select(g => new CentralizedStockDto
            {
                ProductId = g.Key,
                ProductSku = g.First().Product?.SKU ?? string.Empty,
                ProductName = g.First().Product?.Name ?? string.Empty,
                TotalQuantity = g.Sum(i => i.Quantity),
                Breakdown = g.Select(i => new PointOfSaleStockDto
                {
                    PointOfSaleId = i.PointOfSaleId,
                    PointOfSaleName = i.PointOfSale?.Name ?? string.Empty,
                    Quantity = i.Quantity
                }).ToList()
            })
            .OrderBy(s => s.ProductName)
            .ToList();

        var totalCount = groupedByProduct.Count;
        var pagedItems = groupedByProduct
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PaginatedCentralizedStockResult
        {
            Items = pagedItems,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    /// <inheritdoc/>
    public async Task<CentralizedStockDto?> GetStockBreakdownAsync(Guid productId)
    {
        var inventories = await _inventoryRepository.FindByProductAsync(productId, activeOnly: true);

        if (!inventories.Any())
        {
            return null;
        }

        var firstInventory = inventories.First();
        return new CentralizedStockDto
        {
            ProductId = productId,
            ProductSku = firstInventory.Product?.SKU ?? string.Empty,
            ProductName = firstInventory.Product?.Name ?? string.Empty,
            TotalQuantity = inventories.Sum(i => i.Quantity),
            Breakdown = inventories.Select(i => new PointOfSaleStockDto
            {
                PointOfSaleId = i.PointOfSaleId,
                PointOfSaleName = i.PointOfSale?.Name ?? string.Empty,
                Quantity = i.Quantity
            }).ToList()
        };
    }

    /// <inheritdoc/>
    public async Task<List<InventoryDto>> SearchInventoryAsync(Guid pointOfSaleId, string query)
    {
        if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
        {
            return new List<InventoryDto>();
        }

        // Get all active inventory for the point of sale
        var inventories = await _inventoryRepository.FindByPointOfSaleAsync(pointOfSaleId, activeOnly: true);

        // Filter by product name or SKU (case-insensitive)
        var searchTerm = query.Trim().ToLowerInvariant();
        var filteredInventories = inventories
            .Where(i => 
                (i.Product != null && i.Product.Name.ToLowerInvariant().Contains(searchTerm)) ||
                (i.Product != null && i.Product.SKU.ToLowerInvariant().Contains(searchTerm))
            )
            .OrderBy(i => i.Product?.Name)
            .Take(20) // Limit results for autocomplete
            .Select(i => MapToDto(i, i.Product, i.PointOfSale))
            .ToList();

        return filteredInventories;
    }

    #endregion

    #region Stock Adjustment Operations

    /// <inheritdoc/>
    public async Task<StockAdjustmentResult> AdjustStockAsync(StockAdjustmentRequest request, Guid userId)
    {
        // Validate reason is provided
        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return new StockAdjustmentResult
            {
                Success = false,
                ErrorMessage = "El motivo del ajuste es requerido."
            };
        }

        if (request.Reason.Length > 500)
        {
            return new StockAdjustmentResult
            {
                Success = false,
                ErrorMessage = "El motivo del ajuste no puede exceder 500 caracteres."
            };
        }

        // Find inventory
        var inventory = await _inventoryRepository.FindByProductAndPointOfSaleAsync(
            request.ProductId, request.PointOfSaleId);

        if (inventory == null || !inventory.IsActive)
        {
            return new StockAdjustmentResult
            {
                Success = false,
                ErrorMessage = "El producto no está asignado a este punto de venta."
            };
        }

        // Calculate new quantity
        var quantityBefore = inventory.Quantity;
        var quantityAfter = quantityBefore + request.QuantityChange;

        // Validate non-negative stock
        if (quantityAfter < 0)
        {
            return new StockAdjustmentResult
            {
                Success = false,
                ErrorMessage = $"El ajuste resultaría en stock negativo ({quantityAfter}). Stock actual: {quantityBefore}."
            };
        }

        await _unitOfWork.BeginTransactionAsync();

        try
        {
            // Update inventory
            inventory.Quantity = quantityAfter;
            inventory.LastUpdatedAt = DateTime.UtcNow;
            await _inventoryRepository.UpdateAsync(inventory);

            // Create movement record
            var movement = new InventoryMovement
            {
                InventoryId = inventory.Id,
                UserId = userId,
                MovementType = MovementType.Adjustment,
                QuantityChange = request.QuantityChange,
                QuantityBefore = quantityBefore,
                QuantityAfter = quantityAfter,
                Reason = request.Reason,
                MovementDate = DateTime.UtcNow
            };

            await _movementRepository.AddAsync(movement);
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();

            _logger.LogInformation(
                "Stock adjusted for product {ProductId} at POS {PointOfSaleId}: {Before} -> {After} ({Change})",
                request.ProductId, request.PointOfSaleId, quantityBefore, quantityAfter, request.QuantityChange);

            return new StockAdjustmentResult
            {
                Success = true,
                Inventory = MapToDto(inventory, inventory.Product, inventory.PointOfSale),
                QuantityBefore = quantityBefore,
                QuantityAfter = quantityAfter
            };
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync();
            _logger.LogError(ex, "Error during stock adjustment, transaction rolled back");
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<BatchStockAdjustmentResult> AdjustBatchAsync(
        BatchStockAdjustmentRequest request,
        Guid userId)
    {
        var reason = request.Reason.Trim();
        var lines = request.Lines
            .OrderBy(l => l.ProductId)
            .ToList();

        await _unitOfWork.BeginTransactionAsync();

        try
        {
            var lockedRows = new Dictionary<Guid, Inventory?>();
            foreach (var line in lines)
            {
                var locked = await _inventoryRepository.LockByProductAndPointOfSaleAsync(
                    line.ProductId,
                    request.PointOfSaleId);
                lockedRows[line.ProductId] = locked;
            }

            foreach (var line in lines)
            {
                if (!lockedRows.TryGetValue(line.ProductId, out var inventory)
                    || inventory is not { IsActive: true })
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return new BatchStockAdjustmentResult
                    {
                        Success = false,
                        ErrorMessage = "El producto no está asignado a este punto de venta"
                    };
                }

                var quantityAfter = inventory.Quantity + line.QuantityChange;
                if (quantityAfter < 0)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    return new BatchStockAdjustmentResult
                    {
                        Success = false,
                        ErrorMessage = "El stock no puede ser negativo"
                    };
                }
            }

            var appliedLines = new List<BatchStockAdjustmentLineResult>();

            foreach (var line in lines)
            {
                var inventory = lockedRows[line.ProductId]!;
                var quantityBefore = inventory.Quantity;
                var quantityAfter = quantityBefore + line.QuantityChange;

                inventory.Quantity = quantityAfter;
                inventory.LastUpdatedAt = DateTime.UtcNow;
                await _inventoryRepository.UpdateAsync(inventory);

                var movement = new InventoryMovement
                {
                    InventoryId = inventory.Id,
                    UserId = userId,
                    MovementType = MovementType.Adjustment,
                    QuantityChange = line.QuantityChange,
                    QuantityBefore = quantityBefore,
                    QuantityAfter = quantityAfter,
                    Reason = reason,
                    MovementDate = DateTime.UtcNow
                };

                await _movementRepository.AddAsync(movement);

                appliedLines.Add(new BatchStockAdjustmentLineResult
                {
                    ProductId = line.ProductId,
                    QuantityBefore = quantityBefore,
                    QuantityAfter = quantityAfter,
                    QuantityChange = line.QuantityChange
                });
            }

            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();

            return new BatchStockAdjustmentResult
            {
                Success = true,
                Lines = appliedLines
            };
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync();
            _logger.LogError(ex, "Error during batch stock adjustment, transaction rolled back");
            throw;
        }
    }

    #endregion

    #region Stock Transfer Operations

    /// <inheritdoc/>
    public async Task<PaginatedTransferSourceResult> GetTransferSourceAsync(
        Guid pointOfSaleId,
        int page = 1,
        int pageSize = 50)
    {
        page = Math.Max(1, page);
        pageSize = Math.Min(Math.Max(1, pageSize), MaxTransferPageSize);

        var pointOfSale = await _pointOfSaleRepository.GetByIdAsync(pointOfSaleId);
        if (pointOfSale == null)
        {
            return new PaginatedTransferSourceResult
            {
                Success = false,
                ErrorMessage = $"Punto de venta con ID '{pointOfSaleId}' no encontrado."
            };
        }

        if (!pointOfSale.IsActive)
        {
            return new PaginatedTransferSourceResult
            {
                Success = false,
                ErrorMessage = "El punto de venta no está activo"
            };
        }

        var (inventories, totalCount) = await _inventoryRepository.GetActivePositiveStockPageAsync(
            pointOfSaleId, page, pageSize);

        return new PaginatedTransferSourceResult
        {
            Success = true,
            Items = inventories.Select(i => new TransferSourceItemDto
            {
                ProductId = i.ProductId,
                ProductSku = i.Product?.SKU ?? string.Empty,
                ProductName = i.Product?.Name ?? string.Empty,
                Quantity = i.Quantity
            }).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    /// <inheritdoc/>
    public async Task<StockTransferResult> TransferAsync(StockTransferRequest request, Guid userId)
    {
        if (request.OriginPointOfSaleId == request.DestinationPointOfSaleId)
        {
            return new StockTransferResult
            {
                Success = false,
                ErrorMessage = "El origen y el destino deben ser distintos"
            };
        }

        var originPos = await _pointOfSaleRepository.GetByIdAsync(request.OriginPointOfSaleId);
        var destinationPos = await _pointOfSaleRepository.GetByIdAsync(request.DestinationPointOfSaleId);

        if (originPos == null || destinationPos == null)
        {
            return new StockTransferResult
            {
                Success = false,
                ErrorMessage = "Punto de venta de origen o destino no encontrado."
            };
        }

        if (!originPos.IsActive || !destinationPos.IsActive)
        {
            return new StockTransferResult
            {
                Success = false,
                ErrorMessage = "El punto de venta no está activo"
            };
        }

        var linesToMove = request.Lines
            .Where(l => l.Quantity > 0)
            .OrderBy(l => l.ProductId)
            .ToList();

        if (linesToMove.Count == 0)
        {
            return new StockTransferResult
            {
                Success = false,
                ErrorMessage = "No hay productos que trasladar"
            };
        }

        var note = request.Note?.Trim();
        var originReason = $"Traslado a {destinationPos.Name}";
        var destinationReason = $"Traslado desde {originPos.Name}";
        if (!string.IsNullOrEmpty(note))
        {
            originReason += $" — {note}";
            destinationReason += $" — {note}";
        }

        if (originReason.Length > MaxReasonLength || destinationReason.Length > MaxReasonLength)
        {
            return new StockTransferResult
            {
                Success = false,
                ErrorMessage = "El motivo supera 500 caracteres"
            };
        }

        var transferId = Guid.NewGuid();
        var productIds = linesToMove.Select(l => l.ProductId).ToList();

        await _unitOfWork.BeginTransactionAsync();

        try
        {
            var originInventories = new Dictionary<Guid, Inventory?>();
            foreach (var productId in productIds)
            {
                var locked = await _inventoryRepository.LockByProductAndPointOfSaleAsync(
                    productId, request.OriginPointOfSaleId);
                originInventories[productId] = locked;
            }

            var destinationInventories = new Dictionary<Guid, Inventory?>();
            foreach (var productId in productIds)
            {
                var locked = await _inventoryRepository.LockByProductAndPointOfSaleAsync(
                    productId, request.DestinationPointOfSaleId);
                destinationInventories[productId] = locked;
            }

            foreach (var line in linesToMove)
            {
                originInventories.TryGetValue(line.ProductId, out var originInventory);
                var available = originInventory is { IsActive: true } ? originInventory.Quantity : 0;

                if (line.Quantity > available)
                {
                    var sku = originInventory?.Product?.SKU;
                    if (string.IsNullOrEmpty(sku))
                    {
                        var product = await _productRepository.GetByIdAsync(line.ProductId);
                        sku = product?.SKU ?? line.ProductId.ToString();
                    }

                    await _unitOfWork.RollbackTransactionAsync();
                    return new StockTransferResult
                    {
                        Success = false,
                        ErrorMessage =
                            $"El stock de '{sku}' en origen ya no alcanza (disponible: {available}, solicitado: {line.Quantity})"
                    };
                }
            }

            foreach (var line in linesToMove)
            {
                var originInventory = originInventories[line.ProductId]
                    ?? throw new InvalidOperationException("Origen de traslado inconsistente tras validación.");
                var quantityBeforeOrigin = originInventory.Quantity;
                var quantityAfterOrigin = quantityBeforeOrigin - line.Quantity;

                originInventory.Quantity = quantityAfterOrigin;
                originInventory.LastUpdatedAt = DateTime.UtcNow;
                await _inventoryRepository.UpdateAsync(originInventory);

                var destinationInventory = destinationInventories[line.ProductId];
                if (destinationInventory == null)
                {
                    destinationInventory = new Inventory
                    {
                        ProductId = line.ProductId,
                        PointOfSaleId = request.DestinationPointOfSaleId,
                        Quantity = line.Quantity,
                        IsActive = true,
                        LastUpdatedAt = DateTime.UtcNow
                    };
                    await _inventoryRepository.AddAsync(destinationInventory);
                    destinationInventories[line.ProductId] = destinationInventory;
                }
                else
                {
                    if (!destinationInventory.IsActive)
                    {
                        destinationInventory.IsActive = true;
                    }

                    destinationInventory.Quantity += line.Quantity;
                    destinationInventory.LastUpdatedAt = DateTime.UtcNow;
                    await _inventoryRepository.UpdateAsync(destinationInventory);
                }

            }

            await _unitOfWork.SaveChangesAsync();

            var movementTimestamp = DateTime.UtcNow;
            foreach (var line in linesToMove)
            {
                var originInventory = originInventories[line.ProductId]!;
                var destinationInventory = destinationInventories[line.ProductId]!;
                var quantityBeforeOrigin = originInventory.Quantity + line.Quantity;
                var quantityBeforeDest = destinationInventory.Quantity - line.Quantity;

                await _movementRepository.AddAsync(new InventoryMovement
                {
                    InventoryId = originInventory.Id,
                    UserId = userId,
                    MovementType = MovementType.Transfer,
                    TransferId = transferId,
                    QuantityChange = -line.Quantity,
                    QuantityBefore = quantityBeforeOrigin,
                    QuantityAfter = originInventory.Quantity,
                    Reason = originReason,
                    MovementDate = movementTimestamp
                });

                await _movementRepository.AddAsync(new InventoryMovement
                {
                    InventoryId = destinationInventory.Id,
                    UserId = userId,
                    MovementType = MovementType.Transfer,
                    TransferId = transferId,
                    QuantityChange = line.Quantity,
                    QuantityBefore = quantityBeforeDest,
                    QuantityAfter = destinationInventory.Quantity,
                    Reason = destinationReason,
                    MovementDate = movementTimestamp
                });
            }

            await _unitOfWork.SaveChangesAsync();

            var componentLines = new List<ProductTransferComponentLine>();
            foreach (var line in linesToMove)
            {
                var name = originInventories[line.ProductId]?.Product?.Name;
                if (string.IsNullOrEmpty(name))
                {
                    var product = await _productRepository.GetByIdAsync(line.ProductId);
                    name = product?.Name ?? line.ProductId.ToString();
                }

                componentLines.Add(new ProductTransferComponentLine
                {
                    ProductId = line.ProductId,
                    ProductName = name,
                    Quantity = line.Quantity
                });
            }

            var componentError = await _componentInventoryService.TransferWithProductsAsync(
                componentLines,
                request.OriginPointOfSaleId,
                request.DestinationPointOfSaleId,
                transferId,
                userId,
                originReason,
                destinationReason);
            if (componentError != null)
            {
                await _unitOfWork.RollbackTransactionAsync();
                return new StockTransferResult { Success = false, ErrorMessage = componentError };
            }

            await _unitOfWork.CommitTransactionAsync();

            _logger.LogInformation(
                "Stock transfer {TransferId} from POS {OriginId} to POS {DestinationId}: {LineCount} products",
                transferId, request.OriginPointOfSaleId, request.DestinationPointOfSaleId, linesToMove.Count);

            return new StockTransferResult
            {
                Success = true,
                TransferId = transferId
            };
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync();
            _logger.LogError(ex, "Error during stock transfer, transaction rolled back");
            throw;
        }
    }

    #endregion

    #region Sales Integration Operations

    /// <inheritdoc/>
    public async Task<SaleMovementResult> CreateSaleMovementAsync(
        Guid productId,
        Guid pointOfSaleId,
        Guid saleId,
        int quantity,
        Guid userId)
    {
        // Validate quantity
        if (quantity <= 0)
        {
            return new SaleMovementResult
            {
                Success = false,
                ErrorMessage = "La cantidad debe ser mayor que cero."
            };
        }

        var inventory = await _inventoryRepository.LockByProductAndPointOfSaleAsync(productId, pointOfSaleId);

        if (inventory == null || !inventory.IsActive)
        {
            return new SaleMovementResult
            {
                Success = false,
                ErrorMessage = "El producto no está asignado a este punto de venta."
            };
        }

        // Validate sufficient stock
        if (inventory.Quantity < quantity)
        {
            return new SaleMovementResult
            {
                Success = false,
                ErrorMessage = $"Stock insuficiente. Disponible: {inventory.Quantity}, Solicitado: {quantity}."
            };
        }

        var quantityBefore = inventory.Quantity;
        var quantityAfter = quantityBefore - quantity;

        // NOTE: This method is designed to be called within an existing transaction
        // (e.g., from SalesService), so it does NOT manage its own transaction.
        // The caller is responsible for transaction management and commit/rollback.

        try
        {
            // Update inventory (atomic operation)
            inventory.Quantity = quantityAfter;
            inventory.LastUpdatedAt = DateTime.UtcNow;
            await _inventoryRepository.UpdateAsync(inventory);

            // Create movement record
            var movement = new InventoryMovement
            {
                InventoryId = inventory.Id,
                SaleId = saleId,
                UserId = userId,
                MovementType = MovementType.Sale,
                QuantityChange = -quantity, // Negative for sales
                QuantityBefore = quantityBefore,
                QuantityAfter = quantityAfter,
                Reason = null, // Sales don't need a reason
                MovementDate = DateTime.UtcNow
            };

            await _movementRepository.AddAsync(movement);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation(
                "Sale movement created for product {ProductId} at POS {PointOfSaleId} (Sale {SaleId}): {Before} -> {After} (-{Quantity})",
                productId, pointOfSaleId, saleId, quantityBefore, quantityAfter, quantity);

            return new SaleMovementResult
            {
                Success = true,
                Inventory = MapToDto(inventory, inventory.Product, inventory.PointOfSale),
                Movement = MapMovementToDto(movement, inventory),
                QuantityBefore = quantityBefore,
                QuantityAfter = quantityAfter
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during sale movement creation");
            
            return new SaleMovementResult
            {
                Success = false,
                ErrorMessage = "Error al crear el movimiento de venta."
            };
        }
    }

    /// <inheritdoc/>
    public async Task<SaleMovementResult> CreateReturnMovementAsync(
        Guid productId,
        Guid pointOfSaleId,
        Guid returnId,
        int quantity,
        Guid userId)
    {
        // Validate quantity
        if (quantity <= 0)
        {
            return new SaleMovementResult
            {
                Success = false,
                ErrorMessage = "La cantidad debe ser mayor que cero."
            };
        }

        // Find inventory
        var inventory = await _inventoryRepository.FindByProductAndPointOfSaleAsync(productId, pointOfSaleId);

        if (inventory == null || !inventory.IsActive)
        {
            return new SaleMovementResult
            {
                Success = false,
                ErrorMessage = "El producto no está asignado a este punto de venta."
            };
        }

        var quantityBefore = inventory.Quantity;
        var quantityAfter = quantityBefore + quantity; // Positive for returns (adding stock back)

        // NOTE: This method is designed to be called within an existing transaction
        // (e.g., from ReturnService), so it does NOT manage its own transaction.
        // The caller is responsible for transaction management and commit/rollback.

        try
        {
            // Update inventory (atomic operation)
            inventory.Quantity = quantityAfter;
            inventory.LastUpdatedAt = DateTime.UtcNow;
            await _inventoryRepository.UpdateAsync(inventory);

            // Create movement record
            var movement = new InventoryMovement
            {
                InventoryId = inventory.Id,
                ReturnId = returnId,
                UserId = userId,
                MovementType = MovementType.Return,
                QuantityChange = quantity, // Positive for returns
                QuantityBefore = quantityBefore,
                QuantityAfter = quantityAfter,
                Reason = null, // Returns don't need a reason in movement (reason is in Return entity)
                MovementDate = DateTime.UtcNow
            };

            await _movementRepository.AddAsync(movement);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation(
                "Return movement created for product {ProductId} at POS {PointOfSaleId} (Return {ReturnId}): {Before} -> {After} (+{Quantity})",
                productId, pointOfSaleId, returnId, quantityBefore, quantityAfter, quantity);

            return new SaleMovementResult
            {
                Success = true,
                Inventory = MapToDto(inventory, inventory.Product, inventory.PointOfSale),
                Movement = MapMovementToDto(movement, inventory),
                QuantityBefore = quantityBefore,
                QuantityAfter = quantityAfter
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during return movement creation");
            
            return new SaleMovementResult
            {
                Success = false,
                ErrorMessage = "Error al crear el movimiento de devolución."
            };
        }
    }

    #endregion

    #region Private Methods

    private static InventoryDto MapToDto(Inventory inventory, Product? product, PointOfSale? pointOfSale)
    {
        return new InventoryDto
        {
            Id = inventory.Id,
            ProductId = inventory.ProductId,
            ProductSku = product?.SKU ?? string.Empty,
            ProductName = product?.Name ?? string.Empty,
            PointOfSaleId = inventory.PointOfSaleId,
            PointOfSaleName = pointOfSale?.Name ?? string.Empty,
            Quantity = inventory.Quantity,
            IsActive = inventory.IsActive,
            LastUpdatedAt = inventory.LastUpdatedAt,
            CreatedAt = inventory.CreatedAt
        };
    }

    private static InventoryMovementDto MapMovementToDto(InventoryMovement movement, Inventory inventory)
    {
        return new InventoryMovementDto
        {
            Id = movement.Id,
            InventoryId = movement.InventoryId,
            ProductId = inventory.ProductId,
            ProductSku = inventory.Product?.SKU ?? string.Empty,
            ProductName = inventory.Product?.Name ?? string.Empty,
            PointOfSaleId = inventory.PointOfSaleId,
            PointOfSaleName = inventory.PointOfSale?.Name ?? string.Empty,
            MovementType = movement.MovementType,
            QuantityChange = movement.QuantityChange,
            QuantityBefore = movement.QuantityBefore,
            QuantityAfter = movement.QuantityAfter,
            Reason = movement.Reason,
            UserId = movement.UserId,
            UserName = movement.User?.FullName ?? string.Empty,
            MovementDate = movement.MovementDate,
            CreatedAt = movement.CreatedAt,
            TransferId = movement.TransferId
        };
    }

    #endregion
}


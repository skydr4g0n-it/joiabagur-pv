using FluentAssertions;
using JoiabagurPV.Application.DTOs.Components;
using JoiabagurPV.Application.Services;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Interfaces.Repositories;
using Moq;

namespace JoiabagurPV.Tests.UnitTests.Application;

public class ComponentInventoryServiceTests
{
    private readonly Mock<IComponentInventoryRepository> _inventory = new();
    private readonly Mock<IProductComponentRepository> _components = new();
    private readonly Mock<IProductComponentAssignmentRepository> _assignments = new();
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<IUserPointOfSaleRepository> _userPos = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly ComponentInventoryService _sut;

    public ComponentInventoryServiceTests()
    {
        _sut = new ComponentInventoryService(
            _inventory.Object,
            _components.Object,
            _assignments.Object,
            _products.Object,
            _userPos.Object,
            _uow.Object);
    }

    [Fact]
    public async Task Assign_FlagOff_CreatesRow()
    {
        var component = new ProductComponent
        {
            Id = Guid.NewGuid(),
            Description = "Cadena A",
            Kind = ProductComponentKind.Cadena,
            IsActive = true
        };
        var posId = Guid.NewGuid();
        _components.Setup(r => r.GetByIdAsync(component.Id)).ReturnsAsync(component);
        _inventory.Setup(r => r.FindAsync(component.Id, posId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ComponentInventory?)null);
        _inventory.Setup(r => r.AddAsync(It.IsAny<ComponentInventory>()))
            .ReturnsAsync((ComponentInventory row) => row);

        var result = await _sut.AssignAsync(new AssignComponentInventoryRequest
        {
            ComponentId = component.Id,
            PointOfSaleId = posId
        });

        result.Quantity.Should().Be(0);
        result.IsActive.Should().BeTrue();
        result.Kind.Should().Be(ProductComponentKind.Cadena);
    }

    [Fact]
    public async Task Assign_Duplicate_Throws()
    {
        var component = new ProductComponent
        {
            Id = Guid.NewGuid(),
            Description = "Cadena A",
            Kind = ProductComponentKind.Cadena,
            IsActive = true
        };
        var posId = Guid.NewGuid();
        _components.Setup(r => r.GetByIdAsync(component.Id)).ReturnsAsync(component);
        _inventory.Setup(r => r.FindAsync(component.Id, posId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ComponentInventory { ComponentId = component.Id, PointOfSaleId = posId, Quantity = 4, IsActive = true });

        var act = () => _sut.AssignAsync(new AssignComponentInventoryRequest
        {
            ComponentId = component.Id,
            PointOfSaleId = posId
        });

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task Unassign_QuantityPositive_Throws()
    {
        var id = Guid.NewGuid();
        _inventory.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(new ComponentInventory
        {
            Id = id,
            Quantity = 2,
            IsActive = true
        });

        var act = () => _sut.UnassignAsync(id);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task List_OperatorOtherPos_Throws()
    {
        var posId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _userPos.Setup(r => r.GetAssignmentAsync(userId, posId)).ReturnsAsync((UserPointOfSale?)null);

        var act = () => _sut.ListAsync(posId, 1, 50, userId, isAdmin: false);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task Adjust_MixedDeltas_WritesAdjustmentMovements()
    {
        var posId = Guid.NewGuid();
        var a = new ComponentInventory { Id = Guid.NewGuid(), PointOfSaleId = posId, Quantity = 2, IsActive = true };
        var b = new ComponentInventory { Id = Guid.NewGuid(), PointOfSaleId = posId, Quantity = 0, IsActive = true };
        _inventory.Setup(r => r.GetByIdAsync(a.Id)).ReturnsAsync(a);
        _inventory.Setup(r => r.GetByIdAsync(b.Id)).ReturnsAsync(b);
        var movements = new List<ComponentInventoryMovement>();
        _inventory.Setup(r => r.AddMovementAsync(It.IsAny<ComponentInventoryMovement>(), It.IsAny<CancellationToken>()))
            .Callback<ComponentInventoryMovement, CancellationToken>((m, _) => movements.Add(m))
            .Returns(Task.CompletedTask);

        await _sut.AdjustAsync(new AdjustComponentInventoryRequest
        {
            PointOfSaleId = posId,
            Reason = "Recepción",
            Lines =
            [
                new() { ComponentInventoryId = a.Id, Delta = 3 },
                new() { ComponentInventoryId = b.Id, Delta = 1 }
            ]
        }, Guid.NewGuid());

        a.Quantity.Should().Be(5);
        b.Quantity.Should().Be(1);
        movements.Should().HaveCount(2);
        movements.Should().OnlyContain(m => m.MovementType == MovementType.Adjustment);
        movements.Single(m => m.ComponentInventoryId == a.Id).QuantityBefore.Should().Be(2);
        movements.Single(m => m.ComponentInventoryId == a.Id).QuantityAfter.Should().Be(5);
    }

    [Fact]
    public async Task Adjust_NegativeResult_Throws()
    {
        var posId = Guid.NewGuid();
        var row = new ComponentInventory { Id = Guid.NewGuid(), PointOfSaleId = posId, Quantity = 1, IsActive = true };
        _inventory.Setup(r => r.GetByIdAsync(row.Id)).ReturnsAsync(row);

        var act = () => _sut.AdjustAsync(new AdjustComponentInventoryRequest
        {
            PointOfSaleId = posId,
            Reason = "Error",
            Lines = [new() { ComponentInventoryId = row.Id, Delta = -2 }]
        }, Guid.NewGuid());

        await act.Should().ThrowAsync<ArgumentException>();
        row.Quantity.Should().Be(1);
        _inventory.Verify(r => r.AddMovementAsync(It.IsAny<ComponentInventoryMovement>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ListMovements_NoDates_ReturnsLast30Days()
    {
        var posId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var recent = new ComponentInventoryMovement
        {
            Id = Guid.NewGuid(),
            MovementDate = DateTime.UtcNow.AddDays(-10),
            MovementType = MovementType.Adjustment,
            ComponentInventory = new ComponentInventory
            {
                PointOfSaleId = posId,
                Component = new ProductComponent { Description = "Cadena" }
            }
        };
        var old = new ComponentInventoryMovement
        {
            Id = Guid.NewGuid(),
            MovementDate = DateTime.UtcNow.AddDays(-40),
            ComponentInventory = new ComponentInventory
            {
                Component = new ProductComponent { Description = "Vieja" }
            }
        };

        _inventory.Setup(r => r.ListMovementsAsync(posId, It.IsAny<DateTime>(), null, 1, 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid _, DateTime from, DateTime? _, int _, int _, CancellationToken _) =>
                new List<ComponentInventoryMovement> { recent, old }.Where(m => m.MovementDate >= from).ToList());
        _inventory.Setup(r => r.CountMovementsAsync(posId, It.IsAny<DateTime>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid _, DateTime from, DateTime? _, CancellationToken _) =>
                new List<ComponentInventoryMovement> { recent, old }.Count(m => m.MovementDate >= from));

        var result = await _sut.ListMovementsAsync(posId, null, null, 1, 50, userId, isAdmin: true);

        result.Items.Should().ContainSingle(m => m.Id == recent.Id);
        result.Items.Should().NotContain(m => m.Id == old.Id);
    }
}

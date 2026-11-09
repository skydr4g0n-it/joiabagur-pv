using ClosedXML.Excel;
using FluentAssertions;
using JoiabagurPV.Application.DTOs.Inventory;
using JoiabagurPV.Application.Services;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Interfaces.Repositories;
using Moq;

namespace JoiabagurPV.Tests.UnitTests.Application;

public class InventoryMovementReportServiceTests
{
    private readonly Mock<IInventoryMovementRepository> _movementRepositoryMock = new();
    private readonly InventoryMovementReportService _service;

    public InventoryMovementReportServiceTests()
    {
        _service = new InventoryMovementReportService(_movementRepositoryMock.Object);
    }

    [Fact]
    public async Task GetReportAsync_OutputModelOmitted_ReturnsSummaryRows()
    {
        var productId = Guid.NewGuid();
        _movementRepositoryMock
            .Setup(r => r.GetMovementSummaryByProductAsync(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                null,
                null))
            .ReturnsAsync(new List<MovementSummaryProjection>
            {
                new(productId, "Anillo", "JOY-001", 5, 2, 3)
            });

        var result = await _service.GetReportAsync(CreateRequest(outputModel: null));

        result.Items.Should().ContainSingle();
        result.Items[0].Should().BeOfType<InventoryMovementSummaryRow>()
            .Which.ProductId.Should().Be(productId);
    }

    [Fact]
    public async Task GetReportAsync_ProductSearchProvided_PassesSearchToSummaryRepository()
    {
        var request = CreateRequest(productSearch: "ring");
        _movementRepositoryMock
            .Setup(r => r.GetMovementSummaryByProductAsync(
                request.StartDate!.Value,
                request.EndDate!.Value,
                null,
                "ring"))
            .ReturnsAsync(new List<MovementSummaryProjection>());

        await _service.GetReportAsync(request);

        _movementRepositoryMock.Verify(r => r.GetMovementSummaryByProductAsync(
            request.StartDate!.Value,
            request.EndDate!.Value,
            null,
            "ring"), Times.Once);
    }

    [Fact]
    public async Task GetReportAsync_DetailOutput_ReturnsSaleAndReturnIds()
    {
        var saleId = Guid.NewGuid();
        var movementId = Guid.NewGuid();
        _movementRepositoryMock
            .Setup(r => r.GetMovementDetailRowsAsync(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                null,
                null,
                1,
                20))
            .ReturnsAsync((new List<MovementDetailProjection>
            {
                new(
                    movementId,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "Anillo",
                    "JOY-001",
                    Guid.NewGuid(),
                    "Centro",
                    MovementType.Sale,
                    -1,
                    10,
                    9,
                    Guid.NewGuid(),
                    "Admin User",
                    null,
                    DateTime.UtcNow,
                    saleId,
                    null,
                    null)
            }, 1));

        var result = await _service.GetReportAsync(CreateRequest(outputModel: "detail"));

        result.Items.Should().ContainSingle();
        var detail = result.Items[0].Should().BeOfType<InventoryMovementDetailRow>().Subject;
        detail.Id.Should().Be(movementId);
        detail.SaleId.Should().Be(saleId);
        detail.ReturnId.Should().BeNull();
    }

    [Fact]
    public async Task GetReport_DetailTransfer_IncludesSharedTransferId()
    {
        var transferId = Guid.NewGuid();
        var movementId1 = Guid.NewGuid();
        var movementId2 = Guid.NewGuid();
        _movementRepositoryMock
            .Setup(r => r.GetMovementDetailRowsAsync(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                null,
                null,
                1,
                20))
            .ReturnsAsync((new List<MovementDetailProjection>
            {
                new(
                    movementId1,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "Anillo",
                    "JOY-001",
                    Guid.NewGuid(),
                    "Centro",
                    MovementType.Transfer,
                    -3,
                    10,
                    7,
                    Guid.NewGuid(),
                    "Admin User",
                    "Traslado a Destino",
                    DateTime.UtcNow,
                    null,
                    null,
                    transferId),
                new(
                    movementId2,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "Anillo",
                    "JOY-001",
                    Guid.NewGuid(),
                    "Destino",
                    MovementType.Transfer,
                    3,
                    0,
                    3,
                    Guid.NewGuid(),
                    "Admin User",
                    "Traslado desde Centro",
                    DateTime.UtcNow,
                    null,
                    null,
                    transferId)
            }, 2));

        var result = await _service.GetReportAsync(CreateRequest(outputModel: "detail"));

        var details = result.Items.OfType<InventoryMovementDetailRow>().ToList();
        details.Should().HaveCount(2);
        details[0].TransferId.Should().Be(transferId);
        details[1].TransferId.Should().Be(transferId);
        details[0].MovementTypeName.Should().Be("Transfer");
    }

    [Fact]
    public async Task ExportReport_DetailTransfer_WritesTrasladoColumn()
    {
        var transferId = Guid.NewGuid();
        var saleId = Guid.NewGuid();
        _movementRepositoryMock
            .Setup(r => r.GetMovementDetailRowsAsync(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                null,
                null,
                null,
                null))
            .ReturnsAsync((new List<MovementDetailProjection>
            {
                new(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "Anillo",
                    "JOY-001",
                    Guid.NewGuid(),
                    "Centro",
                    MovementType.Transfer,
                    -2,
                    5,
                    3,
                    Guid.NewGuid(),
                    "Admin",
                    "Motivo",
                    DateTime.UtcNow,
                    null,
                    null,
                    transferId),
                new(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "Collar",
                    "JOY-002",
                    Guid.NewGuid(),
                    "Centro",
                    MovementType.Sale,
                    -1,
                    5,
                    4,
                    Guid.NewGuid(),
                    "Admin",
                    null,
                    DateTime.UtcNow,
                    saleId,
                    null,
                    null)
            }, 2));

        var (stream, _) = await _service.ExportReportAsync(CreateRequest(outputModel: "detail"));

        using var workbook = new XLWorkbook(stream);
        var ws = workbook.Worksheet("Detalle movimientos");
        ws.Cell(1, 13).GetString().Should().Be("Traslado");
        ws.Cell(2, 2).GetString().Should().Be("Traslado");
        ws.Cell(2, 13).GetString().Should().Be(transferId.ToString());
        ws.Cell(3, 2).GetString().Should().Be("Sale");
        ws.Cell(3, 13).GetString().Should().BeEmpty();
    }

    [Fact]
    public async Task ExportReportAsync_DetailOutput_IgnoresSummarySorting()
    {
        _movementRepositoryMock
            .Setup(r => r.GetMovementDetailRowsAsync(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                null,
                null,
                null,
                null))
            .ReturnsAsync((new List<MovementDetailProjection>(), 0));

        await _service.ExportReportAsync(CreateRequest(outputModel: "detail", sortBy: "difference"));

        _movementRepositoryMock.Verify(r => r.GetMovementSummaryByProductAsync(
            It.IsAny<DateTime>(),
            It.IsAny<DateTime>(),
            It.IsAny<Guid?>(),
            It.IsAny<string?>()), Times.Never);
    }

    private static InventoryMovementReportFilterRequest CreateRequest(
        string? outputModel = "summary",
        string? productSearch = null,
        string? sortBy = null)
    {
        return new InventoryMovementReportFilterRequest
        {
            OutputModel = outputModel,
            ProductSearch = productSearch,
            StartDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            EndDate = new DateTime(2025, 1, 31, 23, 59, 59, DateTimeKind.Utc),
            Page = 1,
            PageSize = 20,
            SortBy = sortBy,
            SortDirection = "desc"
        };
    }
}

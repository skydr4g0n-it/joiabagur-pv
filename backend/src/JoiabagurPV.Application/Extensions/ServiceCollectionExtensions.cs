using FluentValidation;
using JoiabagurPV.Application.Configuration;
using JoiabagurPV.Application.GiftCards;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JoiabagurPV.Application.Extensions;

/// <summary>
/// Extension methods for configuring application services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds application services to the dependency injection container.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection with application services added.</returns>
    public static IServiceCollection AddApplication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        // Register validators from the assembly
        services.AddValidatorsFromAssembly(typeof(ServiceCollectionExtensions).Assembly);

        // Register authentication services
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();

        // Register user management services
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IUserPointOfSaleService, UserPointOfSaleService>();

        // Register point of sale management services
        services.AddScoped<IPointOfSaleService, PointOfSaleService>();
        services.AddScoped<ICashRegisterService, CashRegisterService>();
        services.AddScoped<IPointOfSaleCommissionTierService, PointOfSaleCommissionTierService>();
        services.AddScoped<IPosCommissionReportService, PosCommissionReportService>();

        // Register payment method management services
        services.AddScoped<IPaymentMethodService, PaymentMethodService>();

        // Register shared services
        services.AddSingleton<IExcelTemplateService, ExcelTemplateService>();

        // Register product management services
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IExcelImportService, ExcelImportService>();
        services.AddScoped<IProductPhotoService, ProductPhotoService>();

        // Register inventory management services
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IStockImportService, StockImportService>();
        services.AddScoped<IInventoryMovementService, InventoryMovementService>();
        services.AddScoped<IStockValidationService, StockValidationService>();

        // Register gift card services
        services.AddSingleton<GiftCardCodeGenerator>();
        services.AddScoped<IGiftCardService, GiftCardService>();

        // Register sales management services
        services.AddScoped<ISalesService, SalesService>();
        services.AddScoped<IPaymentMethodValidationService, PaymentMethodValidationService>();
        services.AddScoped<IImageCompressionService, ImageCompressionService>();

        // Register returns management services
        services.AddScoped<IReturnService, ReturnService>();

        // Register dashboard services
        services.AddMemoryCache();
        services.AddScoped<IDashboardService, DashboardService>();

        // Register component management services (EP10)
        services.AddScoped<IProductComponentService, ProductComponentService>();
        services.AddScoped<IComponentAssignmentService, ComponentAssignmentService>();
        services.AddScoped<IComponentInventoryService, ComponentInventoryService>();
        services.AddScoped<IComponentTemplateService, ComponentTemplateService>();
        services.AddScoped<IComponentReportService, ComponentReportService>();

        // Register report services
        services.AddScoped<IInventoryMovementReportService, InventoryMovementReportService>();

        // Register image recognition services
        services.AddScoped<IImageRecognitionService, ImageRecognitionService>();
        services.AddScoped<IModelHealthService, ModelHealthService>();

        // Register QR code services
        services.AddScoped<IQrCodeService, QrCodeService>();

        services.AddCatalogAi();
        services.AddCatalogClassification(configuration);

        // Register background services
        services.AddHostedService<ModelTrainingBackgroundService>();

        return services;
    }

    /// <summary>
    /// Binds and validates profile review policy thresholds.
    /// </summary>
    public static IServiceCollection AddProfileReview(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ProfileReviewOptions>()
            .Bind(configuration.GetSection(ProfileReviewOptions.SectionName))
            .Validate(
                o => o.TagAutoApproveThreshold is >= 0 and <= 1,
                $"{ProfileReviewOptions.SectionName}:TagAutoApproveThreshold must be between 0 and 1.")
            .Validate(
                o => o.MinimumFieldConfidence is >= 0 and <= 1,
                $"{ProfileReviewOptions.SectionName}:MinimumFieldConfidence must be between 0 and 1.")
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.SamplingSeed),
                $"{ProfileReviewOptions.SectionName}:SamplingSeed must not be empty.")
            .Validate(
                o => o.QuotaPerStratum > 0,
                $"{ProfileReviewOptions.SectionName}:QuotaPerStratum must be greater than zero.")
            .ValidateOnStart();

        return services;
    }
}
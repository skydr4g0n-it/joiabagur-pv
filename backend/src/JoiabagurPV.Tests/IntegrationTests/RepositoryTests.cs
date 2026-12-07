using FluentAssertions;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Interfaces.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace JoiabagurPV.Tests.IntegrationTests;

/// <summary>
/// Integration tests for repository functionality.
/// </summary>
[Collection(RepositoryTestCollection.Name)]
public class RepositoryTests
{
    private readonly TestDatabaseFixture _fixture;

    public RepositoryTests(TestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

  private static Collection NewCollection(string name) => new() { Name = name };

    [Fact]
    public async Task Repository_ShouldAddAndRetrieveEntity()
    {
        using var scope = _fixture.ScopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRepository<Collection>>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var entity = NewCollection("Repo Test Collection");

        var addedEntity = await repository.AddAsync(entity);
        await unitOfWork.SaveChangesAsync();

        var retrievedEntity = await repository.GetByIdAsync(addedEntity.Id);

        retrievedEntity.Should().NotBeNull();
        retrievedEntity!.Id.Should().Be(addedEntity.Id);
        retrievedEntity.CreatedAt.Should().Be(addedEntity.CreatedAt);
    }

    [Fact]
    public async Task Repository_ShouldUpdateEntity()
    {
        using var scope = _fixture.ScopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRepository<Collection>>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var entity = NewCollection("Repo Update Collection");

        var addedEntity = await repository.AddAsync(entity);
        await unitOfWork.SaveChangesAsync();

        addedEntity.Name = "Repo Updated Name";
        await repository.UpdateAsync(addedEntity);
        await unitOfWork.SaveChangesAsync();

        var retrievedEntity = await repository.GetByIdAsync(addedEntity.Id);

        retrievedEntity.Should().NotBeNull();
        retrievedEntity!.Name.Should().Be("Repo Updated Name");
        retrievedEntity.UpdatedAt!.Should().BeAfter(retrievedEntity.CreatedAt);
    }

    [Fact]
    public async Task Repository_ShouldDeleteEntity()
    {
        using var scope = _fixture.ScopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRepository<Collection>>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var entity = NewCollection("Repo Delete Collection");

        var addedEntity = await repository.AddAsync(entity);
        await unitOfWork.SaveChangesAsync();

        var deleted = await repository.DeleteAsync(addedEntity.Id);
        await unitOfWork.SaveChangesAsync();

        deleted.Should().BeTrue();
        var retrievedEntity = await repository.GetByIdAsync(addedEntity.Id);
        retrievedEntity.Should().BeNull();
    }

    [Fact]
    public async Task Repository_ShouldCheckEntityExistence()
    {
        using var scope = _fixture.ScopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRepository<Collection>>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var entity = NewCollection("Repo Exists Collection");

        var addedEntity = await repository.AddAsync(entity);
        await unitOfWork.SaveChangesAsync();

        var exists = await repository.ExistsAsync(addedEntity.Id);
        exists.Should().BeTrue();

        var missing = await repository.ExistsAsync(Guid.NewGuid());
        missing.Should().BeFalse();
    }
}
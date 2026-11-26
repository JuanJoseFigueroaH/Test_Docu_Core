using System.Reflection;
using FluentAssertions;
using NetArchTest.Rules;

namespace DocuCore.ArchitectureTests;

public sealed class LayerDependencyTests
{
    private static readonly Assembly DomainAssembly = typeof(Domain.Entities.BaseEntity).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(Application.DependencyInjection).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(Infrastructure.Persistence.DocuCoreDbContext).Assembly;
    private static readonly Assembly ApiAssembly = typeof(Api.Middleware.GlobalExceptionMiddleware).Assembly;

    [Fact]
    public void Domain_Should_Not_Depend_On_Application()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOn("DocuCore.Application")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "Domain must not depend on Application. Violating types: {0}",
            result.FailingTypeNames is not null ? string.Join(", ", result.FailingTypeNames) : "none");
    }

    [Fact]
    public void Domain_Should_Not_Depend_On_Infrastructure()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOn("DocuCore.Infrastructure")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "Domain must not depend on Infrastructure. Violating types: {0}",
            result.FailingTypeNames is not null ? string.Join(", ", result.FailingTypeNames) : "none");
    }

    [Fact]
    public void Domain_Should_Not_Depend_On_Api()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOn("DocuCore.Api")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "Domain must not depend on API. Violating types: {0}",
            result.FailingTypeNames is not null ? string.Join(", ", result.FailingTypeNames) : "none");
    }

    [Fact]
    public void Domain_Should_Not_Depend_On_EfCore()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOn("Microsoft.EntityFrameworkCore")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "Domain must not depend on EF Core. Violating types: {0}",
            result.FailingTypeNames is not null ? string.Join(", ", result.FailingTypeNames) : "none");
    }

    [Fact]
    public void Application_Should_Not_Depend_On_Infrastructure()
    {
        var result = Types.InAssembly(ApplicationAssembly)
            .ShouldNot()
            .HaveDependencyOn("DocuCore.Infrastructure")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "Application must not depend on Infrastructure. Violating types: {0}",
            result.FailingTypeNames is not null ? string.Join(", ", result.FailingTypeNames) : "none");
    }

    [Fact]
    public void Application_Should_Not_Depend_On_Api()
    {
        var result = Types.InAssembly(ApplicationAssembly)
            .ShouldNot()
            .HaveDependencyOn("DocuCore.Api")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "Application must not depend on API. Violating types: {0}",
            result.FailingTypeNames is not null ? string.Join(", ", result.FailingTypeNames) : "none");
    }

    [Fact]
    public void Infrastructure_Should_Not_Depend_On_Api()
    {
        var result = Types.InAssembly(InfrastructureAssembly)
            .ShouldNot()
            .HaveDependencyOn("DocuCore.Api")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "Infrastructure must not depend on API. Violating types: {0}",
            result.FailingTypeNames is not null ? string.Join(", ", result.FailingTypeNames) : "none");
    }

    [Fact]
    public void Application_Mappings_Should_Depend_On_Domain()
    {
        var result = Types.InAssembly(ApplicationAssembly)
            .That()
            .ResideInNamespace("DocuCore.Application.Mappings")
            .Should()
            .HaveDependencyOn("DocuCore.Domain")
            .GetResult();

        result.IsSuccessful.Should().BeTrue("Application mappers should depend on Domain entities.");
    }

    [Fact]
    public void Infrastructure_Should_Depend_On_Application()
    {
        var result = Types.InAssembly(InfrastructureAssembly)
            .That()
            .ResideInNamespace("DocuCore.Infrastructure.Repositories")
            .And()
            .ArePublic()
            .Should()
            .HaveDependencyOn("DocuCore.Application")
            .GetResult();

        result.IsSuccessful.Should().BeTrue("Infrastructure repositories should depend on Application ports.");
    }
}

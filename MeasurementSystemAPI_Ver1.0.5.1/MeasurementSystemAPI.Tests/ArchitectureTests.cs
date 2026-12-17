using MeasurementSystemAPI.Controllers;
using Microsoft.AspNetCore.Mvc;
using NetArchTest.Rules;

namespace MeasurementSystemAPI.Tests;

/// <summary>
/// ArchUnit 相当のアーキテクチャ制約テスト (NetArchTest.Rules)。
/// レイヤー間の依存方向および命名規約の破壊をコンパイル・テスト段階で検知する。
/// </summary>
[Trait("Category", "Architecture")]
public sealed class ArchitectureTests
{
    private static readonly System.Reflection.Assembly ApiAssembly = typeof(UsersController).Assembly;

    [Fact]
    public void Models_should_not_depend_on_controllers()
    {
        var result = Types.InAssembly(ApiAssembly)
            .That()
            .ResideInNamespace("MeasurementSystemAPI.Models")
            .ShouldNot()
            .HaveDependencyOn("MeasurementSystemAPI.Controllers")
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            $"Models must not depend on Controllers. Violations: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void Services_should_not_depend_on_controllers()
    {
        var result = Types.InAssembly(ApiAssembly)
            .That()
            .ResideInNamespace("MeasurementSystemAPI.Services")
            .ShouldNot()
            .HaveDependencyOn("MeasurementSystemAPI.Controllers")
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            $"Services must not depend on Controllers. Violations: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void Security_should_not_depend_on_controllers()
    {
        var result = Types.InAssembly(ApiAssembly)
            .That()
            .ResideInNamespace("MeasurementSystemAPI.Security")
            .ShouldNot()
            .HaveDependencyOn("MeasurementSystemAPI.Controllers")
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            $"Security must not depend on Controllers. Violations: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void Public_controllers_should_inherit_controller_base_and_end_with_controller()
    {
        var result = Types.InAssembly(ApiAssembly)
            .That()
            .ResideInNamespace("MeasurementSystemAPI.Controllers")
            .And()
            .AreClasses()
            .And()
            .ArePublic()
            .And()
            .DoNotHaveNameEndingWith("Dto")
            .And()
            .DoNotHaveNameEndingWith("Request")
            .And()
            .DoNotHaveNameEndingWith("Response")
            .Should()
            .Inherit(typeof(ControllerBase))
            .And()
            .HaveNameEndingWith("Controller")
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            $"Controllers must inherit ControllerBase and end with 'Controller'. Violations: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}

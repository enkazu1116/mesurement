using MeasurementApp.Service;
using Microsoft.AspNetCore.Mvc;
using NetArchTest.Rules;

namespace MeasurementApp.Server.Tests;

/// <summary>
/// ArchUnit 相当のアーキテクチャ制約テスト (NetArchTest.Rules)。
/// Blazor Server 側のレイヤー依存方向および命名規約の破壊を検知する。
/// </summary>
[Trait("Category", "Architecture")]
public sealed class ArchitectureTests
{
    private static readonly System.Reflection.Assembly BlazorAssembly = typeof(ApiClient).Assembly;

    [Fact]
    public void Models_should_not_depend_on_services_or_components()
    {
        var result = Types.InAssembly(BlazorAssembly)
            .That()
            .ResideInNamespace("MeasurementApp.Models")
            .ShouldNot()
            .HaveDependencyOnAny("MeasurementApp.Service", "MeasurementApp.Components")
            .GetResult();

        Assert.True(
            result.IsSuccessful,
            $"Models must not depend on Service or Components. Violations: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void Controllers_should_inherit_controller_base_and_end_with_controller()
    {
        var result = Types.InAssembly(BlazorAssembly)
            .That()
            .ResideInNamespace("MeasurementApp.Controllers")
            .And()
            .AreClasses()
            .And()
            .ArePublic()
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

using MeasurementSystem.Domain.Common;
using MeasurementSystem.Domain.DocumentStorage;
using MeasurementSystem.Domain.FloorPlan;
using MeasurementSystem.Domain.Identity;
using MeasurementSystem.Domain.Measurement;
using MeasurementSystem.Domain.SiteManagement;
using Xunit;

namespace MeasurementSystem.Domain.Tests;

public sealed class SubdomainTests
{
    [Fact]
    public void EntityIds_EnforcePositiveValuesAndTypeSafety()
    {
        var siteId = SiteId.Create(10);
        var roomId = RoomId.Create(10);

        Assert.Equal(10, siteId.Value);
        Assert.NotEqual<object>(siteId, roomId);
        Assert.Throws<DomainValidationException>(() => WindowId.Create(0));
    }

    [Fact]
    public void CompletionProgress_TracksRateAndAggregates()
    {
        var a = CompletionProgress.Create(2, 4);
        var b = CompletionProgress.Create(2, 2);
        var combined = a.Add(b);

        Assert.False(a.IsComplete);
        Assert.True(b.IsComplete);
        Assert.Equal("4/6", combined.ToString());
        Assert.Equal(67, combined.CompletionPercent);
    }

    [Fact]
    public void PostalCode_NormalizesFullWidthAndHyphens()
    {
        var postal = PostalCode.Create(" １００ー０００１ ");
        Assert.Equal("1000001", postal.Value);
        Assert.Equal("100-0001", postal.ToDisplay());
        Assert.Throws<DomainValidationException>(() => PostalCode.Create("12345"));
    }

    [Fact]
    public void HierarchyNumber_SupportsNextAndShift()
    {
        var first = HierarchyNumber.Create(1);
        Assert.Equal(2, first.Next().Value);
        Assert.Equal(4, first.Shift(3).Value);
        Assert.Throws<DomainValidationException>(() => first.Shift(-1));
    }

    [Fact]
    public void FloorPlanPrimitives_ValidateCoordinatesAndPlacement()
    {
        var cell = GridCell.Create(2, 3);
        var placement = OpeningPlacement.Create(cell, WallEdge.Right, 1);

        Assert.Equal(WallEdge.Right, placement.Edge);
        Assert.Throws<DomainValidationException>(() => GridCell.Create(-1, 0));
        Assert.Throws<DomainValidationException>(() => OpeningPlacement.Create(cell, WallEdge.Top, -1));
    }

    [Fact]
    public void IdentityPrimitives_ValidateLoginIdAndRole()
    {
        var login = LoginId.Create(" user01 ");
        Assert.Equal("user01", login.Value);
        Assert.Throws<DomainValidationException>(() => LoginId.Create("12345678901"));
        Assert.Throws<DomainValidationException>(() => LoginId.Create("user 01"));

        var manager = UserRole.Parse("管理者");
        Assert.Equal(UserRole.Manager, manager);
        Assert.True(manager.CanManageMasters);
        Assert.False(UserRole.Worker.CanManageMasters);
    }

    [Fact]
    public void StorageObjectKey_PreventsPathTraversal()
    {
        var pdfKey = StorageObjectKey.ForFloorPdf(FloorId.Create(5), "floor_5.pdf");
        Assert.Equal("floor-pdfs/5/floor_5.pdf", pdfKey.Value);

        Assert.Throws<DomainValidationException>(() =>
            StorageObjectKey.ForFloorPdf(FloorId.Create(5), "../secret.pdf"));
        Assert.Throws<DomainValidationException>(() =>
            StorageObjectKey.ForWindowPhoto(WindowId.Create(1), "sub/photo.jpg"));
    }

    [Fact]
    public void MeasurementCoreDomain_HasNoDependencyOnOtherSubdomains()
    {
        var assembly = typeof(HeightMeasurementCalculator).Assembly;
        var measurementTypes = assembly
            .GetTypes()
            .Where(t => t.Namespace == "MeasurementSystem.Domain.Measurement")
            .ToList();

        Assert.NotEmpty(measurementTypes);

        var forbiddenNamespaces = new[]
        {
            "MeasurementSystem.Domain.Identity",
            "MeasurementSystem.Domain.SiteManagement",
            "MeasurementSystem.Domain.FloorPlan",
            "MeasurementSystem.Domain.DocumentStorage",
        };

        foreach (var type in measurementTypes)
        {
            var referencedNamespaces = type
                .GetProperties()
                .Select(p => p.PropertyType.Namespace)
                .Concat(type.GetMethods().Select(m => m.ReturnType.Namespace))
                .Concat(type.GetMethods().SelectMany(m => m.GetParameters().Select(p => p.ParameterType.Namespace)))
                .Where(ns => ns is not null)
                .Distinct();

            foreach (var ns in referencedNamespaces)
            {
                Assert.DoesNotContain(ns, forbiddenNamespaces);
            }
        }
    }
}

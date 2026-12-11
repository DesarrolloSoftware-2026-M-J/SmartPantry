using System;
using System.Collections.Generic;
using Shouldly;
using Xunit;

namespace SmartPantry.PantryItems;

public class FefoRulesTests
{
    private static readonly Guid ProductA = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid ProductB = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");

    private static (Guid, Guid, DateOnly?) Row(Guid id, Guid product, DateOnly? date) => (id, product, date);

    private static Guid Id(int n) => Guid.Parse($"00000000-0000-0000-0000-{n:D12}");

    [Fact]
    public void Single_Batch_Is_Not_Marked()
    {
        var result = FefoRules.UseFirstIds(new[] { Row(Id(1), ProductA, new DateOnly(2026, 12, 20)) });

        result.ShouldBeEmpty();
    }

    [Fact]
    public void Two_Batches_Mark_The_One_That_Expires_First()
    {
        var result = FefoRules.UseFirstIds(new[]
        {
            Row(Id(1), ProductA, new DateOnly(2026, 12, 30)),
            Row(Id(2), ProductA, new DateOnly(2026, 12, 15)),
        });

        result.ShouldBe(new HashSet<Guid> { Id(2) });
    }

    [Fact]
    public void Three_Batches_Mark_Only_The_Earliest()
    {
        var result = FefoRules.UseFirstIds(new[]
        {
            Row(Id(1), ProductA, new DateOnly(2026, 12, 30)),
            Row(Id(2), ProductA, new DateOnly(2027, 1, 10)),
            Row(Id(3), ProductA, new DateOnly(2026, 12, 12)),
        });

        result.ShouldBe(new HashSet<Guid> { Id(3) });
    }

    [Fact]
    public void Batch_Without_Date_Does_Not_Count()
    {
        var result = FefoRules.UseFirstIds(new[]
        {
            Row(Id(1), ProductA, new DateOnly(2026, 12, 30)),
            Row(Id(2), ProductA, null),
        });

        result.ShouldBeEmpty();
    }

    [Fact]
    public void Batch_Without_Date_Is_Ignored_But_Others_Still_Compete()
    {
        var result = FefoRules.UseFirstIds(new[]
        {
            Row(Id(1), ProductA, new DateOnly(2026, 12, 30)),
            Row(Id(2), ProductA, null),
            Row(Id(3), ProductA, new DateOnly(2026, 12, 20)),
        });

        result.ShouldBe(new HashSet<Guid> { Id(3) });
    }

    [Fact]
    public void Each_Product_Is_Evaluated_Separately()
    {
        var result = FefoRules.UseFirstIds(new[]
        {
            Row(Id(1), ProductA, new DateOnly(2026, 12, 30)),
            Row(Id(2), ProductA, new DateOnly(2026, 12, 15)),
            Row(Id(3), ProductB, new DateOnly(2026, 12, 10)),
        });

        result.ShouldBe(new HashSet<Guid> { Id(2) });
    }

    [Fact]
    public void Expired_Batch_Counts_And_Goes_First()
    {
        var result = FefoRules.UseFirstIds(new[]
        {
            Row(Id(1), ProductA, new DateOnly(2026, 12, 30)),
            Row(Id(2), ProductA, new DateOnly(2026, 11, 1)),
        });

        result.ShouldBe(new HashSet<Guid> { Id(2) });
    }

    [Fact]
    public void Same_Date_Is_Broken_By_Id()
    {
        var result = FefoRules.UseFirstIds(new[]
        {
            Row(Id(5), ProductA, new DateOnly(2026, 12, 15)),
            Row(Id(2), ProductA, new DateOnly(2026, 12, 15)),
        });

        result.ShouldBe(new HashSet<Guid> { Id(2) });
    }

    [Fact]
    public void No_Items_Gives_Empty_Set()
    {
        FefoRules.UseFirstIds(Array.Empty<(Guid, Guid, DateOnly?)>()).ShouldBeEmpty();
    }
}
using WinSwitch.Core.Mru;
using FluentAssertions;
using Xunit;

namespace WinSwitch.Core.Tests;

public class MruStoreTests
{
    [Fact]
    public void Promote_moves_existing_key_to_front_and_dedupes()
    {
        var mru = new MruStore();
        mru.Promote("a");
        mru.Promote("b");
        mru.Promote("c");
        mru.Promote("a"); // a was oldest, now newest

        mru.Order.Should().Equal(new[] { "a", "c", "b" });
    }

    [Fact]
    public void Previous_returns_second_most_recent()
    {
        var mru = new MruStore();
        mru.Promote("a");
        mru.Previous().Should().BeNull();

        mru.Promote("b"); // now: b, a
        mru.Previous().Should().Be("a");

        mru.Promote("c"); // now: c, b, a
        mru.Previous().Should().Be("b");
    }

    [Fact]
    public void Rank_is_zero_for_most_recent_and_negative_for_unknown()
    {
        var mru = new MruStore();
        mru.Promote("a");
        mru.Promote("b");
        mru.Rank("b").Should().Be(0);
        mru.Rank("a").Should().Be(1);
        mru.Rank("zzz").Should().Be(-1);
    }

    [Fact]
    public void Empty_key_is_ignored()
    {
        var mru = new MruStore();
        mru.Promote("");
        mru.Order.Should().BeEmpty();
    }

    [Fact]
    public void Caps_at_max_items()
    {
        var mru = new MruStore(maxItems: 3);
        mru.Promote("a"); mru.Promote("b"); mru.Promote("c"); mru.Promote("d");
        mru.Order.Should().HaveCount(3);
        mru.Order.Should().NotContain("a"); // oldest evicted
    }

    [Fact]
    public void EnsureTracked_adds_new_key_at_end_without_promoting()
    {
        var mru = new MruStore();
        mru.Promote("a");
        mru.Promote("b"); // order: b, a
        mru.EnsureTracked("c");
        mru.Order.Should().Equal(new[] { "b", "a", "c" });
        mru.Rank("c").Should().Be(2);
    }

    [Fact]
    public void EnsureTracked_does_nothing_for_existing_key()
    {
        var mru = new MruStore();
        mru.Promote("a");
        mru.Promote("b"); // order: b, a
        mru.EnsureTracked("a");
        mru.Order.Should().Equal(new[] { "b", "a" });
        mru.Rank("a").Should().Be(1);
    }

    [Fact]
    public void EnsureTracked_ignores_empty_key()
    {
        var mru = new MruStore();
        mru.EnsureTracked("");
        mru.Order.Should().BeEmpty();
    }

    [Fact]
    public void EnsureTracked_respects_max_items()
    {
        var mru = new MruStore(maxItems: 3);
        mru.Promote("a"); mru.Promote("b"); mru.Promote("c"); // full: c, b, a
        mru.EnsureTracked("d"); // added at end then evicted (oldest = d)
        mru.Order.Should().HaveCount(3);
        mru.Order.Should().NotContain("d");
    }
}

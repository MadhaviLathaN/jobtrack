using JobTrack.Core.Board;
using JobTrack.Core.Entities;

namespace JobTrack.Tests.Core;

public class BoardOrderingTests
{
    private static List<Application> Column(ApplicationStatus status, params string[] companies) =>
        companies.Select((c, i) => new Application { Company = c, Status = status, Position = i }).ToList();

    private static string Order(IEnumerable<Application> column) =>
        string.Join(",", column.OrderBy(a => a.Position).Select(a => $"{a.Company}{a.Position}"));

    [Fact]
    public void Moving_to_another_column_inserts_at_position_and_closes_the_gap()
    {
        var saved = Column(ApplicationStatus.Saved, "A", "B", "C");
        var applied = Column(ApplicationStatus.Applied, "X", "Y");
        var b = saved[1];

        BoardOrdering.Move(b, saved, applied, ApplicationStatus.Applied, position: 1);

        Assert.Equal(ApplicationStatus.Applied, b.Status);
        Assert.Equal("A0,C1", Order(saved.Where(a => a.Status == ApplicationStatus.Saved)));
        Assert.Equal("X0,B1,Y2", Order(applied.Append(b)));
    }

    [Fact]
    public void Moving_within_a_column_reorders_it()
    {
        var saved = Column(ApplicationStatus.Saved, "A", "B", "C");

        BoardOrdering.Move(saved[2], saved, saved, ApplicationStatus.Saved, position: 0);

        Assert.Equal("C0,A1,B2", Order(saved));
    }

    [Theory]
    [InlineData(-5, "B0,X1,Y2")]
    [InlineData(99, "X0,Y1,B2")]
    public void Out_of_range_positions_are_clamped(int position, string expected)
    {
        var saved = Column(ApplicationStatus.Saved, "A", "B");
        var applied = Column(ApplicationStatus.Applied, "X", "Y");

        BoardOrdering.Move(saved[1], saved, applied, ApplicationStatus.Applied, position);

        Assert.Equal(expected, Order(applied.Append(saved[1])));
    }

    [Fact]
    public void Moving_into_an_empty_column_gives_position_zero()
    {
        var saved = Column(ApplicationStatus.Saved, "A");

        BoardOrdering.Move(saved[0], saved, [], ApplicationStatus.Offer, position: 3);

        Assert.Equal(ApplicationStatus.Offer, saved[0].Status);
        Assert.Equal(0, saved[0].Position);
    }

    [Fact]
    public void Removing_a_card_renumbers_the_rest()
    {
        var saved = Column(ApplicationStatus.Saved, "A", "B", "C");

        BoardOrdering.Remove(saved[0], saved);

        Assert.Equal("B0,C1", Order(saved.Skip(1)));
    }
}

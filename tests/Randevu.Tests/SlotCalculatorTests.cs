using Randevu.Domain;

namespace Randevu.Tests;

public class SlotCalculatorTests
{
    private static readonly DateOnly Monday = new(2030, 1, 7);
    private static readonly DateTime DayBefore = new(2030, 1, 6, 12, 0, 0);
    private static readonly WorkingHours[] Morning =
        [new() { Day = DayOfWeek.Monday, Start = new TimeOnly(9, 0), End = new TimeOnly(10, 0) }];

    private static DateTime At(int hour, int minute) => Monday.ToDateTime(new TimeOnly(hour, minute));

    [Fact]
    public void Slots_never_run_past_the_end_of_the_shift()
    {
        var slots = SlotCalculator.FreeSlots(Monday, 30, Morning, [], DayBefore);

        Assert.Equal([At(9, 0), At(9, 15), At(9, 30)], slots.Select(s => s.Start));
    }

    [Fact]
    public void Slots_touching_a_booking_stay_free()
    {
        TimeRange[] busy = [new(At(9, 0), At(9, 30))];

        var slots = SlotCalculator.FreeSlots(Monday, 30, Morning, busy, DayBefore);

        Assert.Equal([At(9, 30)], slots.Select(s => s.Start));
    }

    [Fact]
    public void Past_times_are_not_offered()
    {
        var slots = SlotCalculator.FreeSlots(Monday, 30, Morning, [], now: At(9, 15));

        Assert.Equal([At(9, 30)], slots.Select(s => s.Start));
    }

    [Fact]
    public void A_day_without_a_shift_has_no_slots() =>
        Assert.Empty(SlotCalculator.FreeSlots(Monday.AddDays(1), 30, Morning, [], DayBefore));

    [Fact]
    public void A_service_longer_than_the_shift_has_no_slots() =>
        Assert.Empty(SlotCalculator.FreeSlots(Monday, 90, Morning, [], DayBefore));
}

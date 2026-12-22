namespace Randevu.Domain;

public readonly record struct TimeRange(DateTime Start, DateTime End)
{
    // Biri biterken diğeri başlıyorsa çakışma sayılmaz (10:00-10:30 ile 10:30-11:00 gibi).
    public bool Overlaps(TimeRange other) => Start < other.End && other.Start < End;
}

public static class SlotCalculator
{
    public const int StepMinutes = 15;

    public static List<TimeRange> FreeSlots(
        DateOnly date,
        int durationMinutes,
        IEnumerable<WorkingHours> workingHours,
        IReadOnlyCollection<TimeRange> busy,
        DateTime now)
    {
        if (durationMinutes <= 0)
            throw new ArgumentOutOfRangeException(nameof(durationMinutes));

        var slots = new List<TimeRange>();

        foreach (var shift in workingHours.Where(w => w.Day == date.DayOfWeek).OrderBy(w => w.Start))
        {
            var shiftEnd = date.ToDateTime(shift.End);

            for (var start = date.ToDateTime(shift.Start);
                 start.AddMinutes(durationMinutes) <= shiftEnd;
                 start = start.AddMinutes(StepMinutes))
            {
                var slot = new TimeRange(start, start.AddMinutes(durationMinutes));

                if (slot.Start > now && !busy.Any(slot.Overlaps))
                    slots.Add(slot);
            }
        }

        return slots;
    }
}

namespace SipatOnline.DevelopmentData.Demo;

/// <summary>
/// The week each demo company receives: the six subjects of option 1, one per day, as in the "Seletor de módulos" sheet (a
/// slogan, a date and the videos of the day). Options 2 and 3 stay in the library as alternatives.
/// </summary>
public static class DemoWeek
{
    private const int Option = 1;

    private static readonly DemoDay[] Days =
    [
        new("Ergonomia e atividade física", 1, "Boa postura e movimento, mais saúde em cada momento!", new DateOnly(2026, 11, 9)),
        new("Higiene Mental", 2, "Mente tranquila, trabalho seguro", new DateOnly(2026, 11, 10)),
        new("Comportamento seguro", 3, "Atitudes seguras protegem vidas!", new DateOnly(2026, 11, 11)),
        new("Hábitos de vida", 4, "Pequenos hábitos hoje, mais qualidade de vida amanhã!", new DateOnly(2026, 11, 12)),
        new("Alimentação para uma vida saudável", 5, "Comer bem é cuidar de você", new DateOnly(2026, 11, 13)),
        new("Liderança", 6, "Liderar é cuidar de quem está ao lado", new DateOnly(2026, 11, 16))
    ];

    /// <summary>The only part of the fire training.</summary>
    public static DemoDay FireModule { get; } = new(DemoCourses.Fire.Title, 1, "Saber agir salva vidas", null);

    /// <summary>The day a course is in; null when it is not of the week.</summary>
    public static DemoDay? DayOf(DemoCourse course) => course.Option == Option ? Days.SingleOrDefault(day => day.Subject == course.Title) : null;
}

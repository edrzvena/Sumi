namespace Sumi.Core.Enums;

public enum PracticeMode
{
    /// <summary>Jiplak: trace a faint character.</summary>
    Trace,

    /// <summary>Koreksi otomatis: no guide, every stroke checked at once.</summary>
    Guided,

    /// <summary>Manual: the whole character judged at the end.</summary>
    Manual,

    /// <summary>Hafalan: written from memory during a review.</summary>
    Recall,
}

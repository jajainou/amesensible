namespace AmeSensible.Domain.ValueObjects;

/// <summary>
/// Kind of help: what an AB needs, what an AS offers, what a PDD distributes.
/// </summary>
public enum HelpCategory
{
    Food,
    Clothing,
    Hygiene,
    Book,
    Medicine,
    Blanket,
    Shelter,
    Skill,
    Other,
}

public enum SoulInNeedStatus
{
    /// <summary>Recently reported or confirmed: visible to helpers.</summary>
    Active,

    /// <summary>No activity for too long: hidden and exact position erased.</summary>
    Expired,

    /// <summary>Closed by the reporter or a moderator (the AB is no longer there, has been helped…).</summary>
    Closed,

    /// <summary>Several Sensitive Souls did not find the AB at the reported place: hidden and exact position erased.</summary>
    Gone,
}

public enum NeedStatus
{
    Open,
    TakenCharge,
    Fulfilled,
    Cancelled,
}

public enum OfferStatus
{
    /// <summary>Published: can be reserved by an INT or distributed by its holder.</summary>
    Available,

    /// <summary>Reserved by an INT, waiting to be handed over.</summary>
    Reserved,

    /// <summary>Held by an INT after a handover, not published.</summary>
    InStock,

    /// <summary>Given to an AB, directly or through a PDD.</summary>
    Distributed,

    /// <summary>Withdrawn by its donor, before any handover.</summary>
    Withdrawn,

    /// <summary>Could not be distributed by the INT who received it (expired, damaged…): the reason is recorded.</summary>
    Lost,
}

public enum OfferLossReason
{
    Expired,
    Damaged,
    Missing,
    Other,
}

/// <summary>What deserves the attention of an administrator about an INT. Never a proof, never an automatic sanction.</summary>
public enum IntermediaryAlert
{
    /// <summary>Donations received long ago, without any news.</summary>
    DormantStock,

    /// <summary>Many donations received could not be distributed.</summary>
    ManyLosses,

    /// <summary>Most donations were given to AB reported by the INT itself (also usual for an outreach patrol).</summary>
    SelfReportedSouls,

    /// <summary>Abuses were reported, and not dismissed.</summary>
    AbuseReports,
}

public enum AbuseReason
{
    /// <summary>The donation is sold, or money is asked for it.</summary>
    Resale,

    /// <summary>The donation was declared distributed but was not.</summary>
    FakeDistribution,

    Behaviour,
    Other,
}

public enum AbuseReportStatus
{
    Pending,

    /// <summary>The abuse is confirmed by an administrator.</summary>
    Upheld,

    Dismissed,
}

public enum DistributionPointType
{
    FoodBank,
    SoupKitchen,
    SolidarityFridge,
    VendingMachine,
    Shelter,
    ClothingBank,
    HealthCenter,
    Other,
}

public enum IntermediaryKind
{
    Individual,
    Company,
    Association,
}

public enum IntermediaryApplicationStatus
{
    Pending,
    Approved,
    Rejected,
}

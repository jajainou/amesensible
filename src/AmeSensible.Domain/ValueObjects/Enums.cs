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

    /// <summary>Given to an AB.</summary>
    Distributed,

    /// <summary>Withdrawn by its holder.</summary>
    Withdrawn,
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

using System.Text.Json.Serialization;

namespace SipatOnline.BuildingBlocks.Application;

/// <summary>What one account may do about another. Each one brings the ones before it.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<AccountPower>))]
public enum AccountPower
{
    /// <summary>It is as if the other did not exist.</summary>
    None = 0,

    /// <summary>To see them, and how far they got.</summary>
    See = 1,

    /// <summary>To change their record: name, registration, contact, unit and sector.</summary>
    Record = 2,

    /// <summary>To change their account: login, password, access and deletion.</summary>
    Account = 3,
}

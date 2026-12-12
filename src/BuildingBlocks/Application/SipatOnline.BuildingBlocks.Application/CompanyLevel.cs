using System.Text.Json.Serialization;

namespace SipatOnline.BuildingBlocks.Application;

/// <summary>What an account is in a company. Each level is above the ones before it, and everyone is also a collaborator.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CompanyLevel>))]
public enum CompanyLevel
{
    Collaborator = 0,

    /// <summary>Takes care of some units.</summary>
    Coordinator = 1,

    /// <summary>Takes care of the whole company.</summary>
    Administrator = 2,

    /// <summary>SIPAT Online, which takes care of every company.</summary>
    Operation = 3,
}

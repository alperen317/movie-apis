using System.Text.Json.Serialization;

namespace Movie.Domain.Users;

[JsonConverter(typeof(JsonStringEnumConverter<TastePreferencesStatus>))]
public enum TastePreferencesStatus
{
    [JsonStringEnumMemberName("not_started")]
    NotStarted,

    [JsonStringEnumMemberName("draft")]
    Draft,

    [JsonStringEnumMemberName("completed")]
    Completed,

    [JsonStringEnumMemberName("skipped")]
    Skipped,
}

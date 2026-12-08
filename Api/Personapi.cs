using System.Collections.Generic;
using System.Text.Json.Serialization;
using MySqlConnector;

namespace Personapi;

public class PersonPost
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("age")]
    public int Age { get; set; }

    [JsonPropertyName("difficulty")]
    public string Difficulty { get; set; } = string.Empty;

    [JsonPropertyName("focus")]
    public string Focus { get; set; } = string.Empty;

    [JsonPropertyName("injuries")]
    public string Injuries { get; set; } = string.Empty;

    [JsonPropertyName("gender")]
    public string Gender { get; set; } = string.Empty;
}

public static class PersonEndpoints
{
    private static readonly string[] AllowedFocus =
    [
        "Both",
        "Cardio",
        "Upper Body",
        "Lower Body",
        "Arms"
    ];

    private static readonly string[] AllowedInjuries =
    [
        "Yes",
        "None"
    ];

    private static readonly string[] AllowedDifficulty =
    [
        "Beginner",
        "Intermediate",
        "Advanced"
    ];

    private static readonly string[] AllowedGender =
    [
        "Male",
        "Female",
        "Other"
    ];

    

    public static void MapPersonEndpoints(this WebApplication app, string connectionString)
    {
        app.MapPost("/api/people", (PersonPost post) =>
        {
            var name = post.Name?.Trim() ?? string.Empty;
            var gender = post.Gender?.Trim() ?? string.Empty;
            var difficulty = post.Difficulty?.Trim() ?? string.Empty;
            var focus = post.Focus?.Trim() ?? string.Empty;
            var injuries = string.IsNullOrWhiteSpace(post.Injuries) ? null : post.Injuries.Trim();

            using var connection = new MySqlConnection(connectionString);
            connection.Open();

            var db = new TableMethods(connection);
            var created = db.CreatePerson(name, post.Age, gender, injuries, difficulty, focus);

            return Results.Ok(new
            {
                id = created.Key,
                name = created.Name,
                age = created.Age,
                level = created.Level
            });
        });
    }
}
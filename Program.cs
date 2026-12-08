using MySqlConnector;
using Personapi;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' não configurada.");
var app = builder.Build();



app.UseStaticFiles(); 

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(
        Path.Combine(builder.Environment.ContentRootPath, "assets")),
    RequestPath = "/assets"
});

app.MapPersonEndpoints(connectionString);



app.Run();

public class TableMethods
{
    private readonly MySqlConnection _connection;

    public TableMethods(MySqlConnection connection)
    {
        _connection = connection;
    }

    public int LevelCalc(int personKey)
    {
        var sql = @"
            SELECT
                p.age AS person_age,
                up.age AS profile_age,
                up.injuries,
                up.focus
            FROM people p
            LEFT JOIN user_profiles up ON up.person_key = p.`key`
            WHERE p.`key` = @personKey;";

        using var command = new MySqlCommand(sql, _connection);
        command.Parameters.AddWithValue("@personKey", personKey);

        using var reader = command.ExecuteReader();

        int finalLevel = 0;

        while (reader.Read())
        {
            int age = !reader.IsDBNull(1) ? reader.GetInt32(1) : reader.GetInt32(0);
            string? injuries = reader.IsDBNull(2) ? null : reader.GetString(2);
            string focus = reader.IsDBNull(3) ? "" : reader.GetString(3);

            double score;
            if (age < 18)
                score = 1.0;
            else if (age < 40)
                score = 3.0;
            else
                score = 2.0;

        

            if (focus.Equals("Both", StringComparison.OrdinalIgnoreCase) || focus.Equals("Cardio", StringComparison.OrdinalIgnoreCase))
                score += 1.0;
            else if (focus.Equals("Upper Body", StringComparison.OrdinalIgnoreCase) || focus.Equals("Lower Body", StringComparison.OrdinalIgnoreCase) || focus.Equals("Arms", StringComparison.OrdinalIgnoreCase))
                score += 0.5;

            if (injuries is not null && injuries.Equals("Yes", StringComparison.OrdinalIgnoreCase))
                score -= 1.0;
            else if (injuries is not null && injuries.Equals("None", StringComparison.OrdinalIgnoreCase))
                score += 1.0;

            finalLevel = (int)Math.Round(Math.Clamp(score, 0.0, 5.0), MidpointRounding.AwayFromZero);
        }

        return finalLevel;
    }

    public Person CreatePerson(
        string name,
        int age,
        string gender,
        string? injuries,
        string difficulty,
        string focus)
    {
        var p = new Person
        {
            Name = name,
            Age = age
        };

        var profile = new UserProfile
        {
            Age = age,
            Gender = gender,
            Injuries = string.IsNullOrWhiteSpace(injuries) ? null : injuries,
            Difficulty = difficulty,
            Focus = focus
        };

        var insertPersonSql = @"
            INSERT INTO people (name, age, level)
            VALUES (@name, @age, 0);
            SELECT LAST_INSERT_ID();";

        using (var cmdPerson = new MySqlCommand(insertPersonSql, _connection))
        {
            cmdPerson.Parameters.AddWithValue("@name", p.Name);
            cmdPerson.Parameters.AddWithValue("@age", p.Age);

            p.Key = Convert.ToInt32(cmdPerson.ExecuteScalar());
        }

        profile.PersonKey = p.Key;

        var insertProfileSql = @"
            INSERT INTO user_profiles (person_key, age, gender, injuries, difficulty, focus)
            VALUES (@personKey, @age, @gender, @injuries, @difficulty, @focus);";

        using (var cmdProfile = new MySqlCommand(insertProfileSql, _connection))
        {
            cmdProfile.Parameters.AddWithValue("@personKey", profile.PersonKey);
            cmdProfile.Parameters.AddWithValue("@age", profile.Age);
            cmdProfile.Parameters.AddWithValue("@gender", profile.Gender);
            cmdProfile.Parameters.AddWithValue("@injuries", (object?)profile.Injuries ?? DBNull.Value);
            cmdProfile.Parameters.AddWithValue("@difficulty", profile.Difficulty);
            cmdProfile.Parameters.AddWithValue("@focus", profile.Focus);

            cmdProfile.ExecuteNonQuery();
        }

        p.Level = LevelCalc(p.Key);

        using (var cmdUpdateLevel = new MySqlCommand(
            "UPDATE people SET level = @level WHERE `key` = @key;", _connection))
        {
            cmdUpdateLevel.Parameters.AddWithValue("@level", p.Level);
            cmdUpdateLevel.Parameters.AddWithValue("@key", p.Key);

            cmdUpdateLevel.ExecuteNonQuery();
        }

        return p;
    }

    public List<Person> List()
    {
        var list = new List<Person>();

        using var command = new MySqlCommand(
            "SELECT `key`, name, age, level FROM people ORDER BY `key`;",
            _connection
        );
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            var p = new Person();
            p.Key = reader.GetInt32(0);
            p.Name = reader.GetString(1);
            p.Age = reader.GetInt32(2);
            p.Level = reader.GetInt32(3);
            list.Add(p);
        }

        return list;
    }

    public void Delete(int key)
    {
        using var command = new MySqlCommand(
            "DELETE FROM people WHERE `key` = @key;",
            _connection
        );
        command.Parameters.AddWithValue("@key", key);
        command.ExecuteNonQuery();
    }
}

 public class Person
{
    public int Key { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Age { get; set; }
    public int Level { get; set; }
}

 public class UserProfile
{
    public int Id { get; set; }
    public int PersonKey { get; set; }
    public int Age { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string? Injuries { get; set; }
    public string Difficulty { get; set; } = string.Empty;
    public string Focus { get; set; } = string.Empty;
    public int Level { get; set; }
}


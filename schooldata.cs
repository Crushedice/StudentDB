using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace StudentDB
{
    /// <summary>
    /// Represents a student with every field that the console application collects.
    /// The class doubles as a DTO for JSON serialization handled by <see cref="SchoolDatabase"/>.
    /// </summary>
    public class Student
    {
        /// <summary>
        /// Unique identifier for the student. Generated sequentially when new students are added.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Student's given name.
        /// </summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>
        /// Student's family name.
        /// </summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>
        /// Date of birth captured in the <c>yyyy-MM-dd</c> format inside the UI.
        /// </summary>
        public DateTime DateOfBirth { get; set; }

        /// <summary>
        /// Foreign key pointing to the <see cref="SchoolYear"/> the student belongs to.
        /// </summary>
        public int SchoolYearId { get; set; }

        /// <summary>
        /// Foreign key pointing to the <see cref="SchoolClass"/> the student attends.
        /// </summary>
        public int ClassId { get; set; }

        /// <summary>
        /// Street portion of the student's home address. Protected for basic auth users.
        /// </summary>
        public string HomeAddress { get; set; } = string.Empty;

        /// <summary>
        /// City that complements <see cref="HomeAddress"/>. Also protected for basic auth users.
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Primary contact phone number. Hidden from basic auth users.
        /// </summary>
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gender identity captured as free-form text. Could be replaced with an enum in bigger systems.
        /// </summary>
        public string Gender { get; set; } = string.Empty;

        /// <summary>
        /// Sexual orientation captured as free-form text. Hidden unless privileged access is granted.
        /// </summary>
        public string SexualOrientation { get; set; } = string.Empty;

        /// <summary>
        /// Navigation reference to the associated class. Filled at runtime for convenience.
        /// Marked with <see cref="JsonIgnoreAttribute"/> so the JSON payload only stores the class identifier.
        /// </summary>
        [JsonIgnore]
        public SchoolClass Class { get; set; }

        /// <summary>
        /// Navigation reference to the associated school year. Also ignored during serialization to avoid duplication.
        /// </summary>
        [JsonIgnore]
        public SchoolYear SchoolYear { get; set; }
    }

    /// <summary>
    /// Describes a single class within a school year (for example "A", "B", or "1C").
    /// </summary>
    public class SchoolClass
    {
        /// <summary>
        /// Unique identifier for the class.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Human-friendly class label shown in the UI.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Foreign key referencing the parent <see cref="SchoolYear"/>.
        /// </summary>
        public int SchoolYearId { get; set; }
    }

    /// <summary>
    /// Describes a single academic year, including both the start and end date.
    /// </summary>
    public class SchoolYear
    {
        /// <summary>
        /// Unique identifier for the school year.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// First day of the academic year. In demo data the month defaults to September.
        /// </summary>
        public DateTime StartDate { get; set; }

        /// <summary>
        /// Final day of the academic year. In demo data the month defaults to June.
        /// </summary>
        public DateTime EndDate { get; set; }
    }

    /// <summary>
    /// Lightweight persistence wrapper that reads and writes the student database to disk as JSON.
    /// </summary>
    public class SchoolDatabase
    {
        /// <summary>
        /// Collection of student records currently known to the system.
        /// </summary>
        public List<Student> Students { get; set; } = new List<Student>();

        /// <summary>
        /// All classes available in the school.
        /// </summary>
        public List<SchoolClass> Classes { get; set; } = new List<SchoolClass>();

        /// <summary>
        /// All school years tracked by the system.
        /// </summary>
        public List<SchoolYear> SchoolYears { get; set; } = new List<SchoolYear>();

        /// <summary>
        /// Default file name used when callers do not provide a custom path.
        /// </summary>
        private static readonly string DefaultFileName = "schooldb.json";

        /// <summary>
        /// Shared serializer configuration so load and save behave consistently.
        /// </summary>
        private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            AllowTrailingCommas = true
        };

        /// <summary>
        /// Reads a database snapshot from disk. If the file is missing, a brand-new instance is returned.
        /// </summary>
        /// <param name="filePath">Optional path to override the default storage location.</param>
        public static SchoolDatabase Load(string filePath = null)
        {
            filePath ??= DefaultFileName;

            if (!File.Exists(filePath))
            {
                return new SchoolDatabase();
            }

            var json = File.ReadAllText(filePath);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new SchoolDatabase();
            }

            return JsonSerializer.Deserialize<SchoolDatabase>(json, SerializerOptions) ?? new SchoolDatabase();
        }

        /// <summary>
        /// Persists the current in-memory state to disk using JSON, overwriting any existing snapshot.
        /// </summary>
        /// <param name="filePath">Optional path to override the default storage location.</param>
        public void Save(string filePath = null)
        {
            filePath ??= DefaultFileName;
            var json = JsonSerializer.Serialize(this, SerializerOptions);
            File.WriteAllText(filePath, json);
        }
    }
}

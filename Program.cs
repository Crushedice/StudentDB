using System;
using System.Globalization;
using System.Linq;

namespace StudentDB
{
    /// <summary>
    /// Indicates the amount of information a user may see once they unlock the application.
    /// Basic access hides sensitive data, while Privileged access reveals everything.
    /// </summary>
    internal enum AuthLevel
    {
        Basic,
        Privileged
    }

    /// <summary>
    /// Entry point and user-interface logic for the student database console application.
    /// The class is intentionally verbose and well-commented so new developers can follow along easily.
    /// </summary>
    internal class Program
    {
        /// <summary>
        /// Holds the in-memory representation of all students, classes, and school years.
        /// </summary>
        private static SchoolDatabase _database = new SchoolDatabase();

        /// <summary>
        /// Remembers the level of access granted at startup so every feature can respect the same restrictions.
        /// </summary>
        private static AuthLevel _currentAuthLevel = AuthLevel.Basic;

        /// <summary>
        /// Expected input format for dates that the application reads from the console.
        /// </summary>
        private const string DateFormat = "yyyy-MM-dd";

        /// <summary>
        /// Program entry point. Loads persisted data, establishes an access level via passcode, and starts the menu loop.
        /// </summary>
        /// <param name="args">Unused command line arguments.</param>
        private static void Main(string[] args)
        {
            _database = SchoolDatabase.Load();
            Console.WriteLine($"School Database loaded. Number of students: {_database.Students.Count}");

            _currentAuthLevel = AuthenticationService.PromptForAuthLevel();

            RunMainMenu();
        }

        /// <summary>
        /// Displays the main command menu and routes the user to the appropriate action until they choose to exit.
        /// </summary>
        private static void RunMainMenu()
        {
            while (true)
            {
                Console.WriteLine("\nWhat do you want to do?");
                Console.WriteLine("1 - List students");
                Console.WriteLine("2 - Add a student");
                Console.WriteLine("3 - Remove a student");
                Console.WriteLine("4 - Search for a student");
                Console.WriteLine("5 - Fill database with random demo data");
                Console.WriteLine("0 - Exit");
                Console.Write("Enter your choice: ");
                var input = Console.ReadLine()?.Trim();
                Console.WriteLine();

                switch (input)
                {
                    case "1":
                        ListStudents();
                        break;
                    case "2":
                        AddStudent();
                        break;
                    case "3":
                        RemoveStudent();
                        break;
                    case "4":
                        SearchStudent();
                        break;
                    case "5":
                        DemoDataGenerator.PopulateDemoData(_database);
                        break;
                    case "0":
                        _database.Save();
                        Console.WriteLine("Database saved. Exiting.");
                        return;
                    default:
                        Console.WriteLine("Invalid choice. Try again.");
                        break;
                }
            }
        }

        /// <summary>
        /// Prints every student in the database, respecting the current authorization level when showing sensitive data.
        /// </summary>
        private static void ListStudents()
        {
            if (_database.Students.Count == 0)
            {
                Console.WriteLine("No students found.");
                return;
            }

            foreach (var student in _database.Students)
            {
                DisplayStudent(student);
            }
        }

        /// <summary>
        /// Adds a single student by walking through each property defined in <see cref="Student"/>.
        /// Whenever the database requires related entities, the method helps the user pick or create them.
        /// </summary>
        private static void AddStudent()
        {
            var student = new Student
            {
                Id = _database.Students.Count > 0 ? _database.Students.Max(s => s.Id) + 1 : 1
            };

            Console.WriteLine("Adding a new student. Please provide the requested information.");

            student.FirstName = PromptForRequiredText("First name");
            student.LastName = PromptForRequiredText("Last name");
            student.DateOfBirth = PromptForDate($"Date of birth ({DateFormat})");
            student.HomeAddress = PromptForOptionalText("Home address");
            student.City = PromptForOptionalText("City");
            student.PhoneNumber = PromptForOptionalText("Phone number");
            student.Gender = PromptForOptionalText("Gender");
            student.SexualOrientation = PromptForOptionalText("Sexual orientation");

            var schoolYear = SelectOrCreateSchoolYear();
            student.SchoolYearId = schoolYear.Id;
            student.SchoolYear = schoolYear;

            var schoolClass = SelectOrCreateClass(schoolYear);
            student.ClassId = schoolClass.Id;
            student.Class = schoolClass;

            _database.Students.Add(student);
            Console.WriteLine("Student added with all details captured.");
        }

        /// <summary>
        /// Removes a student that matches the provided identifier if one exists in the database.
        /// </summary>
        private static void RemoveStudent()
        {
            Console.Write("Enter student ID to remove: ");
            if (int.TryParse(Console.ReadLine(), out var id))
            {
                var student = _database.Students.FirstOrDefault(s => s.Id == id);
                if (student != null)
                {
                    _database.Students.Remove(student);
                    Console.WriteLine("Student removed.");
                }
                else
                {
                    Console.WriteLine("Student not found.");
                }
            }
            else
            {
                Console.WriteLine("Invalid ID.");
            }
        }

        /// <summary>
        /// Searches every stored student using a free-text query. Any property that contains the query substring qualifies as a match.
        /// </summary>
        private static void SearchStudent()
        {
            Console.Write("Enter search term (any field): ");
            var query = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(query))
            {
                Console.WriteLine("No query entered. Nothing to search.");
                return;
            }

            query = query.ToLowerInvariant();

            var results = _database.Students.Where(student =>
                student.Id.ToString().Contains(query) ||
                student.FirstName.ToLowerInvariant().Contains(query) ||
                student.LastName.ToLowerInvariant().Contains(query) ||
                student.DateOfBirth.ToString(DateFormat, CultureInfo.InvariantCulture).Contains(query) ||
                (student.HomeAddress ?? string.Empty).ToLowerInvariant().Contains(query) ||
                (student.City ?? string.Empty).ToLowerInvariant().Contains(query) ||
                (student.PhoneNumber ?? string.Empty).ToLowerInvariant().Contains(query) ||
                (student.Gender ?? string.Empty).ToLowerInvariant().Contains(query) ||
                (student.SexualOrientation ?? string.Empty).ToLowerInvariant().Contains(query) ||
                student.SchoolYearId.ToString().Contains(query) ||
                student.ClassId.ToString().Contains(query) ||
                ResolveClassName(student).ToLowerInvariant().Contains(query) ||
                ResolveSchoolYearLabel(student).ToLowerInvariant().Contains(query)
            ).ToList();

            if (results.Count == 0)
            {
                Console.WriteLine("No students found.");
                return;
            }

            foreach (var student in results)
            {
                DisplayStudent(student);
            }
        }

        /// <summary>
        /// Prints a single student's details, hiding sensitive values if the passcode only granted basic access.
        /// </summary>
        private static void DisplayStudent(Student student)
        {
            Console.WriteLine($"ID: {student.Id}");
            Console.WriteLine($"Name: {student.FirstName} {student.LastName}");
            Console.WriteLine($"DOB: {student.DateOfBirth:yyyy-MM-dd}");
            Console.WriteLine($"Address: {FormatSensitive(student.HomeAddress)}");
            Console.WriteLine($"City: {FormatSensitive(student.City)}");
            Console.WriteLine($"Phone: {FormatSensitive(student.PhoneNumber)}");
            Console.WriteLine($"Gender: {student.Gender}");
            Console.WriteLine($"Orientation: {FormatSensitive(student.SexualOrientation)}");
            Console.WriteLine($"Class: {ResolveClassName(student)}");
            Console.WriteLine($"School Year: {ResolveSchoolYearLabel(student)}");
            Console.WriteLine(new string('-', 40));
        }

        /// <summary>
        /// Converts a possibly sensitive string into either the real value (privileged access) or a placeholder message (basic access).
        /// </summary>
        private static string FormatSensitive(string value)
        {
            if (_currentAuthLevel == AuthLevel.Privileged)
            {
                return string.IsNullOrWhiteSpace(value) ? "N/A" : value;
            }

            return string.IsNullOrWhiteSpace(value) ? "N/A" : "[Protected]";
        }

        /// <summary>
        /// Retrieves a human-friendly class name for the supplied student, checking both the navigation property and the shared database lookup.
        /// </summary>
        private static string ResolveClassName(Student student)
        {
            if (student.Class != null && !string.IsNullOrWhiteSpace(student.Class.Name))
            {
                return student.Class.Name;
            }

            var schoolClass = _database.Classes.FirstOrDefault(c => c.Id == student.ClassId);
            return schoolClass?.Name ?? "Not Assigned";
        }

        /// <summary>
        /// Builds a readable label for the supplied student based on the start and end dates of their school year.
        /// </summary>
        private static string ResolveSchoolYearLabel(Student student)
        {
            var schoolYear = student.SchoolYear ?? _database.SchoolYears.FirstOrDefault(y => y.Id == student.SchoolYearId);
            return schoolYear != null
                ? $"{schoolYear.StartDate:yyyy} - {schoolYear.EndDate:yyyy}"
                : "Not Assigned";
        }

        /// <summary>
        /// Prompts the user until a non-empty string is provided.
        /// </summary>
        private static string PromptForRequiredText(string label)
        {
            while (true)
            {
                Console.Write($"{label}: ");
                var input = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(input))
                {
                    return input.Trim();
                }

                Console.WriteLine("This field is required. Please try again.");
            }
        }

        /// <summary>
        /// Reads a free-form text value, allowing the user to leave it blank if the information is unknown.
        /// </summary>
        private static string PromptForOptionalText(string label)
        {
            Console.Write($"{label} (press Enter to skip): ");
            return Console.ReadLine()?.Trim() ?? string.Empty;
        }

        /// <summary>
        /// Walks the user through entering a valid date using the shared <see cref="DateFormat"/> pattern.
        /// </summary>
        private static DateTime PromptForDate(string label)
        {
            while (true)
            {
                Console.Write($"{label}: ");
                var input = Console.ReadLine();
                if (DateTime.TryParseExact(input, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result))
                {
                    return result;
                }

                Console.WriteLine($"Invalid date. Please use the {DateFormat} format.");
            }
        }

        /// <summary>
        /// Helps the user pick an existing school year or create a brand new one if nothing matches their needs.
        /// </summary>
        private static SchoolYear SelectOrCreateSchoolYear()
        {
            while (true)
            {
                PrintExistingSchoolYears();
                Console.Write("Enter the ID of an existing school year or press Enter to create one: ");
                var input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input))
                {
                    return CreateSchoolYear();
                }

                if (int.TryParse(input, out var id))
                {
                    var existing = _database.SchoolYears.FirstOrDefault(y => y.Id == id);
                    if (existing != null)
                    {
                        return existing;
                    }
                }

                Console.WriteLine("Could not find a school year with that ID. Please try again.");
            }
        }

        /// <summary>
        /// Displays a concise list of all school years so the user knows what to choose from.
        /// </summary>
        private static void PrintExistingSchoolYears()
        {
            if (_database.SchoolYears.Count == 0)
            {
                Console.WriteLine("No school years exist yet. A new one will be created.");
                return;
            }

            Console.WriteLine("Existing school years:");
            foreach (var schoolYear in _database.SchoolYears)
            {
                Console.WriteLine($"  ID {schoolYear.Id}: {schoolYear.StartDate:yyyy} - {schoolYear.EndDate:yyyy}");
            }
        }

        /// <summary>
        /// Creates a <see cref="SchoolYear"/> by asking for simple four-digit year boundaries.
        /// </summary>
        private static SchoolYear CreateSchoolYear()
        {
            var startYear = PromptForYear("Start year (yyyy)");
            var endYear = PromptForYear("End year (yyyy)");
            while (endYear <= startYear)
            {
                Console.WriteLine("The end year must be after the start year. Please adjust the values.");
                endYear = PromptForYear("End year (yyyy)");
            }

            var newId = _database.SchoolYears.Count > 0 ? _database.SchoolYears.Max(y => y.Id) + 1 : 1;
            var schoolYear = new SchoolYear
            {
                Id = newId,
                StartDate = new DateTime(startYear, 9, 1),
                EndDate = new DateTime(endYear, 6, 30)
            };
            _database.SchoolYears.Add(schoolYear);
            Console.WriteLine($"Created school year {schoolYear.StartDate:yyyy} - {schoolYear.EndDate:yyyy} with ID {schoolYear.Id}.");
            return schoolYear;
        }

        /// <summary>
        /// Collects a valid four-digit year number from the user.
        /// </summary>
        private static int PromptForYear(string label)
        {
            while (true)
            {
                Console.Write($"{label}: ");
                var input = Console.ReadLine();
                if (int.TryParse(input, out var year) && year >= 1900 && year <= 2100)
                {
                    return year;
                }

                Console.WriteLine("Please enter a valid four-digit year between 1900 and 2100.");
            }
        }

        /// <summary>
        /// Lets the user reuse an existing class within the selected school year or build a new one on the fly.
        /// </summary>
        private static SchoolClass SelectOrCreateClass(SchoolYear schoolYear)
        {
            while (true)
            {
                PrintExistingClasses(schoolYear);
                Console.Write("Enter the ID of an existing class or press Enter to create one: ");
                var input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input))
                {
                    return CreateClass(schoolYear);
                }

                if (int.TryParse(input, out var id))
                {
                    var existing = _database.Classes.FirstOrDefault(c => c.Id == id);
                    if (existing != null)
                    {
                        return existing;
                    }
                }

                Console.WriteLine("Could not find a class with that ID. Please try again.");
            }
        }

        /// <summary>
        /// Shows classes grouped under the supplied school year so users can make an informed selection.
        /// </summary>
        private static void PrintExistingClasses(SchoolYear schoolYear)
        {
            var relevantClasses = _database.Classes.Where(c => c.SchoolYearId == schoolYear.Id).ToList();
            if (relevantClasses.Count == 0)
            {
                Console.WriteLine("No classes exist for that school year yet. A new one will be created.");
                return;
            }

            Console.WriteLine("Existing classes for this school year:");
            foreach (var schoolClass in relevantClasses)
            {
                Console.WriteLine($"  ID {schoolClass.Id}: {schoolClass.Name}");
            }
        }

        /// <summary>
        /// Builds a <see cref="SchoolClass"/> that belongs to the provided school year.
        /// </summary>
        private static SchoolClass CreateClass(SchoolYear schoolYear)
        {
            var name = PromptForRequiredText("Class name");
            var newId = _database.Classes.Count > 0 ? _database.Classes.Max(c => c.Id) + 1 : 1;
            var schoolClass = new SchoolClass
            {
                Id = newId,
                Name = name,
                SchoolYearId = schoolYear.Id
            };
            _database.Classes.Add(schoolClass);
            Console.WriteLine($"Created class '{schoolClass.Name}' with ID {schoolClass.Id}.");
            return schoolClass;
        }

        /// <summary>
        /// Bundles the passcode logic so it is easy to update or replace later.
        /// </summary>
        private static class AuthenticationService
        {
            /// <summary>
            /// Default passcode that grants basic access. Feel free to change it to match your classroom or sample scenario.
            /// </summary>
            private const string DefaultPasscode = "0000";

            /// <summary>
            /// Additional passcode that grants privileged access. Adjust the value to demonstrate stronger permissions.
            /// </summary>
            private const string PrivilegedPasscode = "1234";

            /// <summary>
            /// Asks the user for a passcode and translates it into an <see cref="AuthLevel"/>.
            /// Unknown codes simply fall back to basic access, keeping sensitive information hidden.
            /// </summary>
            public static AuthLevel PromptForAuthLevel()
            {
                Console.WriteLine("Enter the 4-digit passcode for the access level you need.");
                Console.WriteLine($"Press Enter to use the default passcode ({DefaultPasscode}) for limited access.");
                Console.Write("Passcode: ");
                var input = Console.ReadLine()?.Trim();

                if (string.IsNullOrEmpty(input))
                {
                    input = DefaultPasscode;
                }

                if (!IsValidPasscode(input))
                {
                    Console.WriteLine("Passcode must be exactly 4 digits. Defaulting to limited access.");
                    return AuthLevel.Basic;
                }

                if (input == PrivilegedPasscode)
                {
                    Console.WriteLine("Privileged access granted. Sensitive data will be visible.");
                    return AuthLevel.Privileged;
                }

                if (input == DefaultPasscode)
                {
                    Console.WriteLine("Default access granted. Sensitive data will be hidden.");
                    return AuthLevel.Basic;
                }

                Console.WriteLine("Passcode not recognized. Sensitive data will remain hidden.");
                return AuthLevel.Basic;
            }

            /// <summary>
            /// Ensures the provided passcode contains exactly four digits.
            /// </summary>
            private static bool IsValidPasscode(string passcode)
            {
                return passcode.Length == 4 && passcode.All(char.IsDigit);
            }
        }
    }
}

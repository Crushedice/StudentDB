using System;
using System.Collections.Generic;
using System.Linq;

namespace StudentDB
{
    /// <summary>
    /// Creates sample data so learners can quickly see how the rest of the application behaves with meaningful values.
    /// </summary>
    public static class DemoDataGenerator
    {
        /// <summary>
        /// Predefined first names used when building demo students.
        /// </summary>
        private static readonly string[] FirstNames =
        {
            "John", "Jane", "Alex", "Emily", "Chris", "Katie", "Michael", "Sarah", "David", "Laura"
        };

        /// <summary>
        /// Predefined last names used when building demo students.
        /// </summary>
        private static readonly string[] LastNames =
        {
            "Smith", "Johnson", "Williams", "Brown", "Jones", "Garcia", "Miller", "Davis", "Martinez", "Wilson"
        };

        /// <summary>
        /// Sample street addresses for demo student records.
        /// </summary>
        private static readonly string[] Addresses =
        {
            "123 Main St", "456 Oak Ave", "789 Pine Rd", "321 Maple Dr", "654 Elm St"
        };

        /// <summary>
        /// Sample city names paired with the addresses list.
        /// </summary>
        private static readonly string[] Cities =
        {
            "Springfield", "Riverside", "Greenville", "Fairview", "Madison"
        };

        /// <summary>
        /// Common gender values so the generated data feels realistic.
        /// </summary>
        private static readonly string[] Genders =
        {
            "Male", "Female", "Non-binary", "Other"
        };

        /// <summary>
        /// A mix of orientations to demonstrate how sensitive fields behave with differing auth levels.
        /// </summary>
        private static readonly string[] Orientations =
        {
            "Heterosexual", "Homosexual", "Bisexual", "Asexual", "Other"
        };

        /// <summary>
        /// Area code options that form the first three digits of generated phone numbers.
        /// </summary>
        private static readonly string[] PhonePrefixes =
        {
            "202", "303", "404", "505", "606"
        };

        /// <summary>
        /// Adds demo students, classes, and school years to the supplied database. No data is overwritten; new items are appended.
        /// </summary>
        /// <param name="database">Target database instance that should receive the demo data.</param>
        /// <param name="count">Number of students to generate. Defaults to 10.</param>
        public static void PopulateDemoData(SchoolDatabase database, int count = 10)
        {
            if (database == null)
            {
                throw new ArgumentNullException(nameof(database));
            }

            EnsureSchoolYears(database);
            EnsureClasses(database);

            var random = new Random();
            var nextStudentId = database.Students.Count > 0 ? database.Students.Max(s => s.Id) + 1 : 1;

            for (var i = 0; i < count; i++)
            {
                var schoolYear = database.SchoolYears[random.Next(database.SchoolYears.Count)];
                var associatedClasses = database.Classes.Where(c => c.SchoolYearId == schoolYear.Id).ToList();
                if (associatedClasses.Count == 0)
                {
                    // Guarantee at least one class per school year even if the database started empty.
                    var generatedClass = CreateClassForYear(database, schoolYear, random);
                    associatedClasses.Add(generatedClass);
                }

                var schoolClass = associatedClasses[random.Next(associatedClasses.Count)];

                var student = new Student
                {
                    Id = nextStudentId++,
                    FirstName = FirstNames[random.Next(FirstNames.Length)],
                    LastName = LastNames[random.Next(LastNames.Length)],
                    DateOfBirth = DateTime.Now.AddYears(-random.Next(15, 20)).AddDays(random.Next(365)),
                    HomeAddress = Addresses[random.Next(Addresses.Length)],
                    City = Cities[random.Next(Cities.Length)],
                    PhoneNumber = $"{PhonePrefixes[random.Next(PhonePrefixes.Length)]}-{random.Next(100, 1000):000}-{random.Next(1000, 10000):0000}",
                    Gender = Genders[random.Next(Genders.Length)],
                    SexualOrientation = Orientations[random.Next(Orientations.Length)],
                    SchoolYearId = schoolYear.Id,
                    ClassId = schoolClass.Id,
                    SchoolYear = schoolYear,
                    Class = schoolClass
                };

                database.Students.Add(student);
            }

            Console.WriteLine($"{count} demo students added with all fields filled.");
        }

        /// <summary>
        /// Ensures the database always has at least a few school years to work with, building them only when necessary.
        /// </summary>
        private static void EnsureSchoolYears(SchoolDatabase database)
        {
            if (database.SchoolYears.Count > 0)
            {
                return;
            }

            for (var index = 0; index < 3; index++)
            {
                var startYear = 2020 + index;
                var endYear = startYear + 1;
                database.SchoolYears.Add(new SchoolYear
                {
                    Id = index + 1,
                    StartDate = new DateTime(startYear, 9, 1),
                    EndDate = new DateTime(endYear, 6, 30)
                });
            }
        }

        /// <summary>
        /// Makes sure every school year has a corresponding set of classes so students can be attached properly.
        /// </summary>
        private static void EnsureClasses(SchoolDatabase database)
        {
            if (database.Classes.Count > 0 && database.SchoolYears.All(year => database.Classes.Any(c => c.SchoolYearId == year.Id)))
            {
                return;
            }

            foreach (var schoolYear in database.SchoolYears)
            {
                if (database.Classes.Any(c => c.SchoolYearId == schoolYear.Id))
                {
                    continue;
                }

                // Create three simple classes (A, B, C) for each school year to provide variety.
                for (var offset = 0; offset < 3; offset++)
                {
                    CreateClassForYear(database, schoolYear, null, offset);
                }
            }
        }

        /// <summary>
        /// Builds a single class for the supplied school year and returns it.
        /// </summary>
        private static SchoolClass CreateClassForYear(SchoolDatabase database, SchoolYear schoolYear, Random rng, int? offset = null)
        {
            var nextClassId = database.Classes.Count > 0 ? database.Classes.Max(c => c.Id) + 1 : 1;
            var letterOffset = offset ?? (rng != null ? rng.Next(0, 3) : 0);
            var className = ((char)('A' + letterOffset)).ToString();
            var schoolClass = new SchoolClass
            {
                Id = nextClassId,
                Name = className,
                SchoolYearId = schoolYear.Id
            };

            database.Classes.Add(schoolClass);
            return schoolClass;
        }
    }
}

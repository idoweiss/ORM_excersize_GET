using Microsoft.Data.Sqlite;
using ORM.Models;
using System;
using System.Collections.Generic;
using System.IO;

namespace ORM.ServicesV4
{
    class Program
    {
        const string DbPath = "app.db";

        // מוגדר ברמת המחלקה כדי שפעולות הבדיקה יוכלו לגשת אליו
        static UserService userService;

        static void Main(string[] args)
        {
            // ---------------------------------------------------------
            // שלב 0: הכנת הסביבה
            // ---------------------------------------------------------
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("--- Initializing Test Environment ---");
            Console.ResetColor();

            SetupDatabase();

            userService = new UserService();

            // ---------------------------------------------------------
            // 1. בדיקות CRUD ותקינות בסיסית
            // ---------------------------------------------------------
            RunTestCase("Test 1: Regression - Add Standard User", Test1_AddStandardUser);
            RunTestCase("Test 1.5: GetById (ORM Mapping)", Test1_5_GetById);
            RunTestCase("Test 2: Null Value Support", Test2_NullValueSupport);
            RunTestCase("Test 3: Update Method (Deep Verification)", Test3_UpdateMethod);
            RunTestCase("Test 4: Delete Method", Test4_DeleteMethod);

            // ---------------------------------------------------------
            // 2. בדיקות שליפה - תרגול עבור התלמידים
            // ---------------------------------------------------------

            // מטרה: לוודא ש-GetAll מחזירה רשימת עצמים
            RunTestCase("Test 5: GetAll Method", Test5_GetAllMethod);

            // מטרה: לוודא סינון עם אופרטורים
            RunTestCase("Test 6: GetByCondition (Operators)", Test6_GetByCondition);

            // מטרה: לוודא מיון והגבלת כמות שורות
            RunTestCase("Test 7: Ordering and Limit", Test7_OrderingAndLimit);

            Console.WriteLine("\n--------------------------------------------------");
            Console.WriteLine("Tests Completed. Press any key to exit...");
            Console.ReadKey();
        }

        static void Test1_AddStandardUser()
        {
            User student = new User
            {
                Name = "Danny",
                Age = 16,
                Email = "danny@class.com",
                Username = "danny_d",
                Password = "123",
                Role = "Student"
            };

            Console.WriteLine($"   Adding: {student.Name}...");
            userService.Add(student);

            int newId = GetUserIdByName("Danny");
            if (newId == -1)
                throw new Exception("User 'Danny' was NOT found in the database.");
        }

        static void Test1_5_GetById()
        {
            int id = GetUserIdByName("Danny");
            if (id == -1) throw new Exception("Setup failed: Danny not found.");

            Console.WriteLine($"   Retrieving User ID {id} using ORM...");
            // קריאה לפעולה הגנרית בשירות המשתמשים
            User retrieved = userService.GetById(id);

            if (retrieved == null)
                throw new Exception("The GetById method returned null.");

            if (retrieved.Name != "Danny")
                throw new Exception("The Name in the returned עצם does not match.");

            Console.WriteLine($"   Successfully retrieved: {retrieved.Name}");
        }

        static void Test2_NullValueSupport()
        {
            User nullUser = new User
            {
                Name = "MysteryUser",
                Age = 99,
                Email = null,
                Username = null,
                Password = "123",
                Role = "Guest"
            };

            Console.WriteLine($"   Adding user with NULL Email and Username...");
            userService.Add(nullUser);

            int id = GetUserIdByName("MysteryUser");
            if (id == -1)
                throw new Exception("User 'MysteryUser' was NOT found.");

            User storedUser = GetUserById(id);
            if (storedUser.Email != null)
                throw new Exception($"Error: Email should be null, but got '{storedUser.Email}'");
        }

        static void Test3_UpdateMethod()
        {
            int dannyId = GetUserIdByName("Danny");
            if (dannyId == -1) throw new Exception("Setup failed: Could not find 'Danny' to update.");

            User updatedData = new User
            {
                Name = "Danny Updated",
                Age = 17,
                Email = "new_email@test.com",
                Username = "danny_d",
                Password = "123",
                Role = "Student"
            };

            Console.WriteLine($"   Updating User ID {dannyId}...");
            userService.Update(updatedData, dannyId);

            User userFromDb = GetUserById(dannyId);
            if (userFromDb == null) throw new Exception("Critical Error: The user was deleted!");
            if (userFromDb.Name != "Danny Updated") throw new Exception("Update Failed: Name mismatch.");
            if (userFromDb.Age != 17) throw new Exception("Update Failed: Age mismatch.");
        }

        static void Test4_DeleteMethod()
        {
            User tempUser = new User { Name = "DeleteMe", Age = 99 };
            userService.Add(tempUser);

            int targetId = GetUserIdByName("DeleteMe");
            Console.WriteLine($"   Deleting User ID {targetId}...");
            userService.Delete(targetId);

            User checkUser = GetUserById(targetId);
            if (checkUser != null)
                throw new Exception("Delete Failed: User was still found.");
        }

        static void Test5_GetAllMethod()
        {
            userService.Add(new User { Name = "ThirdUser", Age = 25 });

            Console.WriteLine("   Fetching all users...");
            List<User> allUsers = userService.GetAll();

            if (allUsers.Count < 3)
                throw new Exception($"Expected at least 3 users, but found {allUsers.Count}.");

            Console.WriteLine($"   Found {allUsers.Count} users successfully.");
        }

        static void Test6_GetByCondition()
        {
            userService.Add(new User { Name = "YoungChild", Age = 10 });
            userService.Add(new User { Name = "Adult", Age = 45 });

            Console.WriteLine("   Searching for users with Age > 40...");
            List<User> results = userService.GetByCondition("Age", ">", 40);

            if (results.Count == 0)
                throw new Exception("GetByCondition failed to find the Adult.");

            if (results[0].Name != "Adult" && results[0].Name != "MysteryUser")
                throw new Exception($"Unexpected user found: {results[0].Name}");
        }

        static void Test7_OrderingAndLimit()
        {
            Console.WriteLine("   Testing Sort (Age DESC) and Limit (2)...");

            List<User> topTwoOldest = userService.GetAll("Age", false, 2);

            if (topTwoOldest.Count != 2)
                throw new Exception($"Limit failed: Expected 2 users, got {topTwoOldest.Count}.");

            if (topTwoOldest[0].Age < topTwoOldest[1].Age)
                throw new Exception("Ordering failed: The first user should be older than the second.");

            Console.WriteLine($"   Oldest: {topTwoOldest[0].Name} ({topTwoOldest[0].Age})");
        }

        static void RunTestCase(string testName, Action testAction)
        {
            Console.WriteLine($"\n{testName}...");
            try
            {
                testAction.Invoke();
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("✅ PASSED");
                Console.ResetColor();
            }
            catch (NotImplementedException)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("⚠️ NOT IMPLEMENTED (Go finish the code!)");
                Console.ResetColor();
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("❌ FAILED");
                Console.WriteLine($"   Error: {ex.Message}");
                Console.ResetColor();
            }
        }

        static void SetupDatabase()
        {
            if (File.Exists(DbPath)) File.Delete(DbPath);
            using (SqliteConnection connection = new SqliteConnection($"Data Source={DbPath}"))
            {
                connection.Open();
                string sql = @"
                    CREATE TABLE IF NOT EXISTS Users (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Name TEXT NOT NULL,
                        Age INTEGER,
                        Email TEXT,
                        Username TEXT,
                        Password TEXT,
                        Role TEXT
                    );";
                using (SqliteCommand command = new SqliteCommand(sql, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
            Console.WriteLine("Database 'app.db' reset successfully.");
        }

        static int GetUserIdByName(string name)
        {
            using (SqliteConnection connection = new SqliteConnection($"Data Source={DbPath}"))
            {
                connection.Open();
                SqliteCommand command = connection.CreateCommand();
                command.CommandText = "SELECT Id FROM Users WHERE Name = @name LIMIT 1";
                command.Parameters.AddWithValue("@name", name);
                object result = command.ExecuteScalar();
                return result != null ? Convert.ToInt32(result) : -1;
            }
        }

        static User GetUserById(int id)
        {
            using (SqliteConnection connection = new SqliteConnection($"Data Source={DbPath}"))
            {
                connection.Open();
                SqliteCommand command = connection.CreateCommand();
                command.CommandText = "SELECT * FROM Users WHERE Id = @id";
                command.Parameters.AddWithValue("@id", id);
                using (SqliteDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new User
                        {
                            Name = reader["Name"].ToString(),
                            Age = Convert.ToInt32(reader["Age"]),
                            Email = reader["Email"] != DBNull.Value ? reader["Email"].ToString() : null,
                            Username = reader["Username"] != DBNull.Value ? reader["Username"].ToString() : null,
                            Password = reader["Password"] != DBNull.Value ? reader["Password"].ToString() : null,
                            Role = reader["Role"] != DBNull.Value ? reader["Role"].ToString() : null
                        };
                    }
                }
            }
            return null;
        }
    }
}
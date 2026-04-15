using Microsoft.Data.Sqlite;
using ORM.Framework;
using System;
using System.Collections.Generic;

namespace ORM.ServicesV4;

public abstract class BaseDBService<T>
{
    // מחרוזת החיבור
    protected DbConnectionManager _connectionManager = new DbConnectionManager("Data Source=app.db");

    protected abstract string GetTableName();
    protected abstract Dictionary<string, object> MapColumnNamesToValues(T item);

    // מיפוי ממילון לאובייקט - דרוש עבור פעולות Get
    protected abstract T MapRowToObject(Dictionary<string, object> rowData);

    // ---------------------------------------------------------
    // 1. ADD METHOD (Implemented for reference)
    // ---------------------------------------------------------
    public void Add(T item)
    {
        Dictionary<string, object> columnsData = MapColumnNamesToValues(item);

        List<string> columnNames = new List<string>();
        List<string> paramNames = new List<string>();

        foreach (string key in columnsData.Keys)
        {
            columnNames.Add(key);
            paramNames.Add("@" + key);
        }

        string cols = string.Join(", ", columnNames);
        string paramsTxt = string.Join(", ", paramNames);

        string sql = "INSERT INTO " + GetTableName() + " (" + cols + ") VALUES (" + paramsTxt + ")";

        using SqliteConnection connection = _connectionManager.OpenConnection();
        using SqliteCommand command = new SqliteCommand(sql, connection);

        foreach (KeyValuePair<string, object> entry in columnsData)
        {
            object safeValue = entry.Value;
            if (safeValue == null)
            {
                safeValue = DBNull.Value;
            }

            command.Parameters.AddWithValue("@" + entry.Key, safeValue);
        }

        command.ExecuteNonQuery();
    }

    // ---------------------------------------------------------
    // 2. UPDATE METHOD (EXERCISE)
    // ---------------------------------------------------------
    public void Update(T item, int id)
    {
        // תרגיל: עליכם לממש עדכון רשומה קיימת לפי מזהה (Id)
        throw new NotImplementedException();
    }

    // ---------------------------------------------------------
    // 3. DELETE METHOD (Implemented for reference)
    // ---------------------------------------------------------
    public void Delete(int id)
    {
        string sql = "DELETE FROM " + GetTableName() + " WHERE Id = @id";

        using SqliteConnection connection = _connectionManager.OpenConnection();
        using SqliteCommand command = new SqliteCommand(sql, connection);

        command.Parameters.AddWithValue("@id", id);

        command.ExecuteNonQuery();
    }

    // ---------------------------------------------------------
    // 4. GET BY ID (Implemented for reference - The "Manual" way)
    // ---------------------------------------------------------
    public T GetById(int id)
    {
        // יצירת השאילתה
        string sql = "SELECT * FROM " + GetTableName() + " WHERE Id = @id";

        // פתיחת חיבור והכנת פקודה
        using SqliteConnection connection = _connectionManager.OpenConnection();
        using SqliteCommand command = new SqliteCommand(sql, connection);

        // הזרקת פרמטרים
        command.Parameters.AddWithValue("@id", id);

        // הרצת השאילתה וקריאת התוצאות
        using SqliteDataReader reader = command.ExecuteReader();

        if (reader.Read())
        {
            // המרה למילון עזר (באמצעות המתודה למטה)
            Dictionary<string, object> rowData = SerializeRow(reader);

            // המרה לאובייקט (באמצעות המתודה האבסטרקטית שהמחלקה היורשת תממש)
            return MapRowToObject(rowData);
        }

        return default(T);
    }

    // ---------------------------------------------------------
    // 5. GET ALL (EXERCISE)
    // ---------------------------------------------------------
    public List<T> GetAll(string orderByColumn = null, bool ascending = true, int limit = 0)
    {
        // תרגיל: עליכם לממש שליפה של כל הרשומות.
        // שימו לב: כאן תצטרכו להשתמש בלולאת while (reader.Read())
        // ולבנות את השאילתה עם ORDER BY ו-LIMIT במידה ונשלחו.
        throw new NotImplementedException();
    }

    // ---------------------------------------------------------
    // 6. GET BY CONDITION (EXERCISE)
    // ---------------------------------------------------------
    /// <summary>
    /// פעולה השולפת רשימת עצמים המקיימים תנאי מסוים, עם אפשרויות מיון והגבלה.
    /// </summary>
    /// <param name="columnName">שם העמודה בטבלה עליה מתבצע הסינון.</param>
    /// <param name="op">האופרטור להשוואה (לדוגמה: "=", ">", "<").</param>
    /// <param name="value">הערך להשוואה מול הנתונים בעמודה.</param>
    /// <param name="orderByColumn">שם העמודה לפיה ימוינו התוצאות (אופציונלי).</param>
    /// <param name="ascending">קביעת סדר המיון - אמת עבור סדר עולה, שקר עבור סדר יורד.</param>
    /// <param name="limit">מספר השורות המקסימלי לשליפה מהמסד (0 מסמל שליפת כל השורות).</param>
    /// <returns>רשימה של עצמים מסוג T העונים על תנאי החיפוש.</returns>
    public List<T> GetByCondition(string columnName, string op, object value, string orderByColumn = null, bool ascending = true, int limit = 0)
    {
        // תרגיל: שליפה גמישה עם אופרטורים (<, >, LIKE)
        throw new NotImplementedException();
    }

    // ---------------------------------------------------------
    // HELPER METHODS (Implemented for reference)
    // ---------------------------------------------------------
    private Dictionary<string, object> SerializeRow(SqliteDataReader reader)
    {
        Dictionary<string, object> row = new Dictionary<string, object>();
        for (int i = 0; i < reader.FieldCount; i++)
        {
            row.Add(reader.GetName(i), reader.GetValue(i));
        }
        return row;
    }
}
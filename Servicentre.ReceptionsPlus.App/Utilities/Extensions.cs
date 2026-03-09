using System.ComponentModel;
using System.Data;

namespace Servicentre.ReceptionsPlus.App.Utilities;

public static class Extensions
{
    public static DataTable ToDataTable<T>(this IEnumerable<T> data)
    {
        var properties = TypeDescriptor.GetProperties(typeof(T));
        var table = new DataTable();
        var skippedPropNames = new HashSet<string>();
        foreach (PropertyDescriptor prop in properties)
        {
            if (!prop.PropertyType.IsSimple())
            {
                skippedPropNames.Add(prop.Name);
                continue;
            }

            table.Columns.Add(
                prop.Name,
                Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType
            );
        }

        foreach (var item in data)
        {
            var row = table.NewRow();
            foreach (PropertyDescriptor prop in properties)
            {
                if (skippedPropNames.Contains(prop.Name))
                    continue;
                row[prop.Name] = prop.GetValue(item) ?? DBNull.Value;
            }

            table.Rows.Add(row);
        }

        return table;
    }

    public static bool IsSimple(this Type type)
    {
        return type.IsPrimitive
               || type.Equals(typeof(string))
               || type.Equals(typeof(DateTime))
               || type.Equals(typeof(decimal));
        // Should I support enum?
    }
}
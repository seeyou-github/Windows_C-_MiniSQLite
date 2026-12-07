namespace MiniSQLite.Models
{
    public enum DatabaseObjectType
    {
        Table,
        View
    }

    public sealed class DatabaseObject
    {
        public DatabaseObject(string name, DatabaseObjectType objectType)
        {
            Name = name;
            ObjectType = objectType;
        }

        public string Name { get; private set; }

        public DatabaseObjectType ObjectType { get; private set; }

        public string TypeDisplayName
        {
            get { return ObjectType == DatabaseObjectType.View ? "View" : "Table"; }
        }
    }
}

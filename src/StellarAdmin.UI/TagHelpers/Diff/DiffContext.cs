namespace StellarAdmin.UI;

internal sealed class DiffContext(DiffOperation operation)
{
    public DiffOperation Operation { get; } = operation;

    public int AddedCount { get; private set; }

    public int RemovedCount { get; private set; }

    public int ModifiedCount { get; private set; }

    public int UnchangedCount { get; private set; }

    public int TotalCount => AddedCount + RemovedCount + ModifiedCount + UnchangedCount;

    public void Record(DiffChange change)
    {
        switch (change)
        {
            case DiffChange.Added:
                AddedCount++;
                break;
            case DiffChange.Removed:
                RemovedCount++;
                break;
            case DiffChange.Modified:
                ModifiedCount++;
                break;
            case DiffChange.Unchanged:
                UnchangedCount++;
                break;
        }
    }
}

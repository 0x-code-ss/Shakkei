using System;

public interface IGardenTask
{
    string TaskCategory { get; }
    bool IsComplete { get; }
    event Action<IGardenTask> OnTaskStatusChanged;
}

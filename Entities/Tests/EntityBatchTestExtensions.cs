namespace Gubbins.Entities.Tests;

internal static class EntityBatchTestExtensions
{
    extension(ChunkSegments<Entity> segments)
    {
        internal List<int> GetIndexes()
        {
            var result = new List<int>(segments.ElementCount);

            foreach (var segment in segments)
            {
                for (var i = 0; i < segment.Length; i++)
                {
                    result.Add(segment[i].Index);
                }
            }

            return result;
        }
    }
}

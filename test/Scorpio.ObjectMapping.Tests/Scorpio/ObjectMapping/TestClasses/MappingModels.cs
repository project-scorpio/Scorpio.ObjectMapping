namespace Scorpio.ObjectMapping.TestClasses
{
    public class ObjectMappingContext
    {
    }

    public class PlainSource
    {
        public string Value { get; set; }
    }

    public class PlainDestination
    {
        public string Value { get; set; }
    }

    public class SpecificObjectMapperSource
    {
        public string Value { get; set; }
    }

    public sealed class SpecificObjectMapperDestination
    {
        public string Value { get; set; }

        public string RoutedBy { get; set; }
    }

    public sealed class SpecificObjectMapper : IObjectMapper<SpecificObjectMapperSource, SpecificObjectMapperDestination>
    {
        public SpecificObjectMapperDestination Map(SpecificObjectMapperSource source) =>
            new SpecificObjectMapperDestination { Value = source.Value, RoutedBy = "specific-new" };

        public SpecificObjectMapperDestination Map(SpecificObjectMapperSource source, SpecificObjectMapperDestination destination)
        {
            destination.Value = source.Value;
            destination.RoutedBy = "specific-existing";
            return destination;
        }
    }

    public class MapToSource : IMapTo<MapToDestination>
    {
        public string Value { get; set; }

        public int MapToNewCalls { get; private set; }

        public int MapToExistingCalls { get; private set; }

        public MapToDestination MapTo()
        {
            MapToNewCalls++;
            return new MapToDestination { Value = Value, RoutedBy = "MapTo()" };
        }

        public void MapTo(MapToDestination destination)
        {
            MapToExistingCalls++;
            destination.Value = Value;
            destination.RoutedBy = "MapTo(existing)";
        }
    }

    public sealed class MapToDestination : IMapFrom<MapToSource>
    {
        public string Value { get; set; }

        public string RoutedBy { get; set; }

        public int MapFromCalls { get; private set; }

        public void MapFrom(MapToSource source)
        {
            MapFromCalls++;
            Value = source.Value;
            RoutedBy = "MapFrom(existing)";
        }
    }

    public class MapFromSource
    {
        public string Value { get; set; }
    }

    public sealed class DerivedMapFromSource : MapFromSource
    {
    }

    public sealed class MapFromDestinationWithSourceConstructor : IMapFrom<MapFromSource>
    {
        public MapFromDestinationWithSourceConstructor(MapFromSource source)
        {
            Source = source;
            UsedSourceConstructor = true;
        }

        public MapFromSource Source { get; }

        public bool UsedSourceConstructor { get; }

        public int MapFromCalls { get; private set; }

        public void MapFrom(MapFromSource source)
        {
            MapFromCalls++;
        }
    }

    public sealed class MapFromDestinationWithBaseSourceConstructor : IMapFrom<DerivedMapFromSource>
    {
        public MapFromDestinationWithBaseSourceConstructor(MapFromSource source)
        {
            Source = source;
        }

        public MapFromSource Source { get; private set; }

        public int MapFromCalls { get; private set; }

        public void MapFrom(DerivedMapFromSource source)
        {
            MapFromCalls++;
            Source = source;
        }
    }

    public sealed class MapFromDestinationWithDefaultConstructor : IMapFrom<MapFromSource>
    {
        public MapFromSource Source { get; private set; }

        public int MapFromCalls { get; private set; }

        public void MapFrom(MapFromSource source)
        {
            MapFromCalls++;
            Source = source;
        }
    }

    public sealed class MapFromDestinationWithUnrelatedConstructor : IMapFrom<MapFromSource>
    {
        public MapFromDestinationWithUnrelatedConstructor()
        {
        }

        public MapFromDestinationWithUnrelatedConstructor(string value)
        {
            ConstructorValue = value;
        }

        public string ConstructorValue { get; }

        public MapFromSource Source { get; private set; }

        public int MapFromCalls { get; private set; }

        public void MapFrom(MapFromSource source)
        {
            MapFromCalls++;
            Source = source;
        }
    }

    public sealed class MapFromDestinationWithMultipleCompatibleConstructors : IMapFrom<MapFromSource>
    {
        public MapFromDestinationWithMultipleCompatibleConstructors()
        {
            SelectedConstructor = "default";
        }

        public MapFromDestinationWithMultipleCompatibleConstructors(MapFromSource source)
        {
            SelectedConstructor = "source";
        }

        public MapFromDestinationWithMultipleCompatibleConstructors(object source)
        {
            SelectedConstructor = "object";
        }

        public string SelectedConstructor { get; }

        public int MapFromCalls { get; private set; }

        public void MapFrom(MapFromSource source)
        {
            MapFromCalls++;
        }
    }

    public sealed class MapFromDestinationWithThrowingConstructor : IMapFrom<MapFromSource>
    {
        public MapFromDestinationWithThrowingConstructor(MapFromSource source)
        {
            throw new System.InvalidOperationException("Constructor failed.");
        }

        public void MapFrom(MapFromSource source)
        {
        }
    }

    public sealed class MapFromDestinationWithoutUsableConstructor : IMapFrom<MapFromSource>
    {
        public MapFromDestinationWithoutUsableConstructor(string value)
        {
            ConstructorValue = value;
        }

        public string ConstructorValue { get; }

        public void MapFrom(MapFromSource source)
        {
        }
    }

    public sealed class MapFromDestinationThatThrows : IMapFrom<MapFromSource>
    {
        public void MapFrom(MapFromSource source) =>
            throw new System.InvalidOperationException("MapFrom failed.");
    }
}

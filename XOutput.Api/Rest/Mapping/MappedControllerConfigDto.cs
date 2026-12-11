using System.Collections.Generic;

namespace XOutput.Rest.Mapping
{
    public class InputMapperDto
    {
        public string Device { get; set; }
        public int InputId { get; set; }
        public double MinValue { get; set; }
        public double MaxValue { get; set; } = 1;
    }

    public class InputMappingSlotDto
    {
        public double CenterPoint { get; set; }
        public List<InputMapperDto> Mappers { get; set; } = new List<InputMapperDto>();
    }

    public class ForceFeedbackMapperDto
    {
        public string Device { get; set; }
        public int InputId { get; set; }
        public bool Big { get; set; }
    }

    public class UpdateMappedControllerMappingRequest
    {
        public string Name { get; set; }
        public Dictionary<string, InputMappingSlotDto> InputMapping { get; set; } = new Dictionary<string, InputMappingSlotDto>();
        public List<ForceFeedbackMapperDto> ForceFeedbackMapping { get; set; } = new List<ForceFeedbackMapperDto>();
    }

    public class MappedControllerMappingDto
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string DeviceType { get; set; }
        public string Emulator { get; set; }
        public bool Active { get; set; }
        public Dictionary<string, InputMappingSlotDto> InputMapping { get; set; } = new Dictionary<string, InputMappingSlotDto>();
        public List<ForceFeedbackMapperDto> ForceFeedbackMapping { get; set; } = new List<ForceFeedbackMapperDto>();
    }
}

using System.Collections.Generic;
using XOutput.Common;
using XOutput.Emulation;
using XOutput.Mapping.Input;
using XOutput.Rest.Mapping;

namespace XOutput.Mapping.Controller
{
    public interface IMappedController {
        string Id { get; }
        string Name { get; set; }
        DeviceTypes DeviceType { get; }
        IDevice Device { get; }

        Dictionary<string, double> GetSources();
        Dictionary<string, double> GetTargets();
        void ConfigureFromDto(UpdateMappedControllerMappingRequest request, IEnumerable<InputDevice> devices);
        void Rebind(IEnumerable<InputDevice> devices);
        MappedControllerMappingDto ToMappingDto();
        void Stop();
    }
}

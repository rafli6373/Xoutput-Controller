using System.Collections.Generic;
using XOutput.Configuration;
using XOutput.Rest.Mapping;

namespace XOutput.Mapping.Controller
{
    [ConfigurationPath("conf/controllers")]
    public class MappedControllersConfig : ConfigurationBase
    {
        public List<MappedControllerMappingDto> Controllers { get; set; } = new List<MappedControllerMappingDto>();
    }
}

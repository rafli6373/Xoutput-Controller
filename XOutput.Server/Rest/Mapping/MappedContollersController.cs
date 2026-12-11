using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using XOutput.Common;
using XOutput.DependencyInjection;
using XOutput.Emulation;
using XOutput.Mapping.Controller;
using XOutput.Rest.Emulation;

namespace XOutput.Rest.Mapping
{
    public class MappedControllersController : Controller
    {
        private readonly MappedControllers mappedControllers;
        private readonly EmulatorService emulatorService;

        [ResolverMethod]
        public MappedControllersController(MappedControllers emulatedControllers, EmulatorService emulatorService)
        {
            this.mappedControllers = emulatedControllers;
            this.emulatorService = emulatorService;
        }

        [HttpGet]
        [Route("/api/mapped/controllers")]
        public ActionResult<IEnumerable<MappedControllerInfo>> ListControllers()
        {
            return mappedControllers.FindAll().Select(ToInfo).ToList();
        }

        [HttpGet]
        [Route("/api/mapped/controllers/{id}")]
        public ActionResult<MappedControllerMappingDto> GetController(string id)
        {
            var controller = mappedControllers.Find(id);
            if (controller == null)
            {
                return NotFound($"Cannot find mapped controller with id {id}");
            }
            return Ok(controller.ToMappingDto());
        }

        [HttpPut]
        [HttpPost]
        [Route("/api/mapped/controllers")]
        public ActionResult<MappedControllerInfo> CreateController([FromBody] CreateControllerRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Name))
            {
                return BadRequest("Controller name is required.");
            }
            if (!Enum.TryParse<DeviceTypes>(request.DeviceType, ignoreCase: true, out var deviceType))
            {
                return BadRequest($"Unknown device type: {request.DeviceType}");
            }
            var controller = mappedControllers.Create(Guid.NewGuid().ToString(), request.Name.Trim(), deviceType);
            return Ok(ToInfo(controller));
        }

        [HttpPut]
        [Route("/api/mapped/controllers/{id}/mapping")]
        public ActionResult<MappedControllerMappingDto> UpdateMapping(string id, [FromBody] UpdateMappedControllerMappingRequest request)
        {
            if (request == null)
            {
                return BadRequest("Mapping request body is required.");
            }
            var updated = mappedControllers.UpdateMapping(id, request);
            if (updated == null)
            {
                return NotFound($"Cannot find mapped controller with id {id}");
            }
            return Ok(updated);
        }

        [HttpPost]
        [Route("/api/mapped/controllers/{id}/automap/{inputDeviceId}")]
        public ActionResult<MappedControllerMappingDto> AutoMap(string id, string inputDeviceId)
        {
            try
            {
                var updated = mappedControllers.AutoMap(id, Uri.UnescapeDataString(inputDeviceId));
                if (updated == null)
                {
                    return NotFound($"Cannot find mapped controller with id {id}");
                }
                return Ok(updated);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [HttpPut]
        [Route("/api/mapped/controllers/{id}/active")]
        public ActionResult StartController(string id)
        {
            var controller = mappedControllers.Find(id);
            if (controller == null) {
                return NotFound($"Cannot find mapped controller with id {id}");
            }
            try
            {
                mappedControllers.Start(controller);
                return StatusCode(204);
            }
            catch (InvalidOperationException ex)
            {
                return StatusCode(503, ex.Message);
            }
        }

        [HttpDelete]
        [Route("/api/mapped/controllers/{id}/active")]
        public ActionResult StopController(string id)
        {
            var controller = mappedControllers.Find(id);
            if (controller == null) {
                return NotFound($"Cannot find mapped controller with id {id}");
            }
            mappedControllers.Stop(controller);
            return StatusCode(204);
        }

        [HttpDelete]
        [Route("/api/mapped/controllers/{id}")]
        public ActionResult DeleteDevice(string id)
        {
            var controller = mappedControllers.Find(id);
            if (controller == null) {
                return NotFound($"Cannot find mapped controller with id {id}");
            }
            mappedControllers.Remove(controller);
            return StatusCode(204);
        }

        private static MappedControllerInfo ToInfo(IMappedController c)
        {
            return new MappedControllerInfo
            {
                Id = c.Id,
                Name = c.Name,
                DeviceType = c.DeviceType.ToString(),
                Emulator = c.Device == null ? null : c.Device.Emulator.ToString(),
                Active = c.Device != null,
            };
        }
    }
}
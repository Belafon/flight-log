namespace FlightLogNet.Controllers
{
    using Facades;
    using Microsoft.AspNetCore.Cors;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.Extensions.Logging;

    using System;
    using System.Collections.Generic;
    
    using Models;

    [ApiController]
    [EnableCors]
    [Route("[controller]")]
    public class AirplaneController(ILogger<AirplaneController> logger, AirplaneFacade airplaneFacade)
        : ControllerBase
    {
        [HttpGet]
        public IEnumerable<AirplaneModel> GetClubAirplanes()
        {
            logger.LogDebug("Getting club airplanes.");
            return airplaneFacade.GetClubAirplanes();
        }
    }
}

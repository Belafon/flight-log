namespace FlightLogNet.Operation
{
    using System.Text;

    using Models;
    using Repositories.Interfaces;

    public class GetExportToCsvOperation(IFlightRepository flightRepository)
    {
        private const string DateFormat = "dd.MM.yyyy HH:mm:ss";

        public byte[] Execute()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Id,TakeoffTime,LandingTime,Immatriculation,Type,Pilot,Copilot,Task");

            var gliders = flightRepository.GetAllFlights(FlightType.Glider);
            var towplanes = flightRepository.GetAllFlights(FlightType.Towplane);

            foreach (var flight in gliders)
            {
                AppendFlightLine(sb, flight);
            }

            foreach (var flight in towplanes)
            {
                AppendFlightLine(sb, flight);
            }

            return Encoding.UTF8.GetBytes(sb.ToString());
        }

        private static void AppendFlightLine(StringBuilder sb, FlightModel flight)
        {
            var landingTime = flight.LandingTime.HasValue
                ? flight.LandingTime.Value.ToString(DateFormat)
                : string.Empty;
            var pilot = flight.Pilot != null
                ? $"{flight.Pilot.FirstName} {flight.Pilot.LastName}"
                : string.Empty;
            var copilot = flight.Copilot != null
                ? $"{flight.Copilot.FirstName} {flight.Copilot.LastName}"
                : string.Empty;

            sb.AppendLine(
                $"{flight.Id}," +
                $"{flight.TakeoffTime.ToString(DateFormat)}," +
                $"{landingTime}," +
                $"{EscapeCsvField(flight.Airplane?.Immatriculation)}," +
                $"{EscapeCsvField(flight.Airplane?.Type)}," +
                $"{EscapeCsvField(pilot)}," +
                $"{EscapeCsvField(copilot)}," +
                $"{EscapeCsvField(flight.Task)}");
        }

        private static string EscapeCsvField(string field)
        {
            if (string.IsNullOrEmpty(field))
                return field ?? string.Empty;

            if (field.Contains(',') || field.Contains('"') || field.Contains('\n'))
                return $"\"{field.Replace("\"", "\"\"")}\"";

            return field;
        }
    }
}

namespace FlightLogNet.Integration
{
    using System.Collections.Generic;
    using System.Linq;

    using Models;

    using Microsoft.Extensions.Configuration;

    using RestSharp;
    using System;

    public class ClubUserDatabase(IConfiguration configuration, IRestClient restClient) : IClubUserDatabase
    {
        // TODO 8.1: Přidejte si / použijte přes dependency injection configuraci

        public bool TryGetClubUser(long memberId, out PersonModel personModel)
        {
            personModel = this.GetClubUsers().FirstOrDefault(person => person.MemberId == memberId);

            return personModel != null;
        }

        public IList<PersonModel> GetClubUsers()
        {
            IList<ClubUser> x = this.ReceiveClubUsers();
            return this.TransformToPersonModel(x);
        }

        private List<ClubUser> ReceiveClubUsers()
        {
            // TODO 8.2: Naimplementujte volání endpointu ClubDB pomocí RestSharp

            var baseUrl = configuration["ClubUsersApi"];
            var request = new RestRequest(baseUrl, Method.Get);

            var response = restClient.Execute(request);
            if (!response.IsSuccessful)
            {
                throw new InvalidOperationException("Failed to retrieve club users.");
            }
            var clubUsersJson = response.Content;
            var clubUsers = System.Text.Json.JsonSerializer.Deserialize<List<ClubUser>>(clubUsersJson);

            return clubUsers; 
        }

        private List<PersonModel> TransformToPersonModel(IList<ClubUser> users)
        {
            return null;
        }
    }
}

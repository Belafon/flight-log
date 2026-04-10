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
            var baseUrl = configuration["ClubUsersApi"];
            var request = new RestRequest(baseUrl, Method.Get);

            var response = restClient.Execute(request);
            if (!response.IsSuccessful)
            {
                throw new InvalidOperationException("Failed to retrieve club users.");
            }
            var clubUsersJson = response.Content;
            var clubUsers = System.Text.Json.JsonSerializer.Deserialize<List<ClubUser>>(clubUsersJson)
                ?? throw new InvalidOperationException("Failed to deserialize club users response.");

            return clubUsers;
        }

        private List<PersonModel> TransformToPersonModel(IList<ClubUser> users)
        {
            return users.Select(u => u.ToPersonModel()).ToList();
        }
    }
}

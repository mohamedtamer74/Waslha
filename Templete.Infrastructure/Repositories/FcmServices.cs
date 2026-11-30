using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using System.Net;
using System.Text;
using Templete.Application.Helpers;
using Templete.Domain.Interfaces;
using Notification = FirebaseAdmin.Messaging.Notification;

namespace Templete.Infrastructure.Repositories
{
    public class FcmServices : IFcmServices
    {
        #region Private Fileds
        private readonly string Scopes = "https://www.googleapis.com/auth/firebase.messaging";
        private readonly FcmSettings _fcmSettings;
        public FcmServices(IOptions<FcmSettings> fcmSettings)
        {
            _fcmSettings = fcmSettings.Value;
        }


        #endregion


        #region Private Methods
        /// <summary>
        /// Get And Refresh Access Token 
        /// </summary>
        /// <returns></returns>
        private async Task<string> GetAccessTokenAsync()
        {
            GoogleCredential googleCredential;
            using (var stream = new FileStream("google.keys/service-account.json", FileMode.Open, FileAccess.Read))
            {
                googleCredential = GoogleCredential.FromStream(stream).CreateScoped(Scopes);
            }

            var token = await googleCredential.UnderlyingCredential.GetAccessTokenForRequestAsync();
            return token;
        }
        #endregion

        public void SendNotification(string device_key, string title, string body)
        {
            string url = "https://fcm.googleapis.com/v1/projects/" + _fcmSettings.AppId + "/messages:send";
            HttpWebRequest httpRequest = (HttpWebRequest)WebRequest.Create(url);
            httpRequest.Method = "POST";
            httpRequest.Headers["Authorization"] = "Bearer " + GetAccessTokenAsync().Result;
            httpRequest.ContentType = "application/json; charset=utf-8";



            FcmNotification fcmNotification = new FcmNotification
            {
                message = new Message
                {
                    Token = device_key,
                    Notification = new Notification
                    {
                        Body = body,
                        Title = title
                    }
                }
            };

            var json = JsonConvert.SerializeObject(fcmNotification, Formatting.Indented);
            byte[] byteArray = Encoding.UTF8.GetBytes(json);
            httpRequest.ContentLength = byteArray.Length;

            try
            {
                using (Stream dataStream = httpRequest.GetRequestStream())
                {
                    dataStream.Write(byteArray, 0, byteArray.Length);
                }

                using (WebResponse tResponse = httpRequest.GetResponse())
                {
                    using (Stream dataStreamResponse = tResponse.GetResponseStream())
                    {
                        using (StreamReader tReader = new StreamReader(dataStreamResponse))
                        {
                            string responseFromServer = tReader.ReadToEnd();
                            // Handle the response as needed
                        }
                    }
                }
            }
            catch (WebException ex)
            {
                using (WebResponse response = ex.Response)
                {
                    HttpWebResponse httpResponse = (HttpWebResponse)response;
                    using (Stream data = response.GetResponseStream())
                    using (var reader = new StreamReader(data))
                    {
                        string text = reader.ReadToEnd();
                        // Log the error message for debugging
                        Console.WriteLine($"Error: {httpResponse.StatusCode}, {text}");
                    }
                }
            }
        }
    }
}

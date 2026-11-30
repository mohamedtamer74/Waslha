namespace Templete.Domain.Interfaces
{
    public interface IFcmServices
    {
        public void SendNotification(string devic_key, string title, string body);
    }
}

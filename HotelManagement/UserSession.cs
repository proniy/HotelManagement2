using System;

namespace HotelManagement
{
    public static class UserSession
    {
        public static User CurrentUser { get; set; }

        public static void Clear()
        {
            CurrentUser = null;
        }
    }

    public class User
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string UserType { get; set; }
        public string Login { get; set; }
        public int? EmployeeId { get; set; }
        public int? ClientId { get; set; }
        public string Role { get; set; }
        public string AccountType { get; set; }
    }
}
using System.Collections.ObjectModel;
using ChudoObuvApp.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ChudoObuvApp.Services
{
    public partial class UserSessionService : ObservableObject
    {
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsAuthenticated))]
        [NotifyPropertyChangedFor(nameof(IsGuest))]
        [NotifyPropertyChangedFor(nameof(CanFilterAndOrder))]
        [NotifyPropertyChangedFor(nameof(CanManageOrders))]
        [NotifyPropertyChangedFor(nameof(CanEditOrders))]
        [NotifyPropertyChangedFor(nameof(DisplayFullName))]
        [NotifyPropertyChangedFor(nameof(DisplayRoleName))]
        private UserAccount? _currentUser;

        public ObservableCollection<CartOrderItem> DraftOrderItems { get; } = new ObservableCollection<CartOrderItem>();

        public bool IsAuthenticated => CurrentUser != null && CurrentUser.RoleType != UserRoleType.Guest;

        public bool IsGuest => !IsAuthenticated;

        public bool CanFilterAndOrder => IsAuthenticated;

        public bool CanManageOrders =>
            CurrentUser != null
            && (CurrentUser.RoleType == UserRoleType.Manager || CurrentUser.RoleType == UserRoleType.Administrator);

        public bool CanEditOrders =>
            CurrentUser != null && CurrentUser.RoleType == UserRoleType.Administrator;

        public string DisplayFullName =>
            CurrentUser == null || CurrentUser.RoleType == UserRoleType.Guest
                ? "Гость"
                : CurrentUser.FullName;

        public string DisplayRoleName =>
            CurrentUser == null || CurrentUser.RoleType == UserRoleType.Guest
                ? "Неавторизованный пользователь"
                : CurrentUser.RoleName;

        public void SetAuthenticatedUser(UserAccount user)
        {
            CurrentUser = user;
        }

        public void Logout()
        {
            DraftOrderItems.Clear();
            CurrentUser = null;
        }
    }
}

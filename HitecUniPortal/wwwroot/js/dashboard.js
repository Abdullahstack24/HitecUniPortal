document.addEventListener("DOMContentLoaded", function () {
    // 1. Sidebar Navigation Logic
    const navItems = document.querySelectorAll(".nav-item");

    navItems.forEach(item => {
        item.addEventListener("click", function (e) {
            e.preventDefault(); // Prevent page reload for now

            // Remove 'active' class from all links
            navItems.forEach(nav => nav.classList.remove("active"));

            // Add 'active' class to the clicked link
            this.classList.add("active");

            // TODO: Later, we can add logic here to hide/show different 
            // sections of the page (Overview, Courses, Fees) based on what was clicked.
            const selectedMenu = this.innerText.trim();
            console.log("Navigated to: " + selectedMenu);
        });
    });

    // 2. Logout Confirmation (Optional UX improvement)
    const logoutBtn = document.querySelector(".btn-logout");
    if (logoutBtn) {
        logoutBtn.addEventListener("click", function (e) {
            const confirmLogout = confirm("Are you sure you want to sign out?");
            if (!confirmLogout) {
                e.preventDefault(); // Stop the form submission if they cancel
            }
        });
    }
});
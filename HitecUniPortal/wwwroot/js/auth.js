function switchTab(tab) {
    document.querySelectorAll('.auth-tab').forEach((t, i) => {
        t.classList.toggle('active', (tab === 'login' && i === 0) || (tab === 'register' && i === 1));
    });
    document.querySelectorAll('.panel').forEach(p => p.classList.remove('active'));
    document.getElementById('panel-' + tab).classList.add('active');
}

function selectRole(el) {
    // Visually select the role
    document.querySelectorAll('#panel-login .role-btn').forEach(b => b.classList.remove('selected'));
    el.classList.add('selected');

    // Update hidden input for C# Backend Binding
    const roleName = el.querySelector('span').innerText;
    document.getElementById('selectedRoleLogin').value = roleName;
}
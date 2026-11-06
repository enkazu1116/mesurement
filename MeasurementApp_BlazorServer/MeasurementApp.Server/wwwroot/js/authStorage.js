window.authStorage = {
    setToken: function (token) {
        sessionStorage.setItem("auth_token", token);
    },
    getToken: function () {
        return sessionStorage.getItem("auth_token");
    },
    removeToken: function () {
        sessionStorage.removeItem("auth_token");
    }
};

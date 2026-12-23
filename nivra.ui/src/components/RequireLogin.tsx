import { Navigate, Outlet } from "react-router-dom";
import { Session } from "../classes/Session.ts";
import { loginPath } from "../Paths.ts";

// Shows the page only to logged in users, everyone else is sent to the login page.
export default function RequireLogin() {
    return Session.instance.isLoggedIn() ? <Outlet /> : <Navigate to={loginPath} replace />;
}
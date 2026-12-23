import './App.css';
import LoginForm from './components/LoginForm.tsx';
import Home from './components/Home.tsx';
import SignUpForm from "./components/SignUpForm.tsx";
import { homePath, leaderboardPath, signupPath, loginPath, chatPath, shopPath, blogPath, friendsPath } from "./Paths.ts"
import Layout from "./components/Layout.tsx";
import Chat from "./components/Chat.tsx";
import Shop from "./components/Shop.tsx";
import Blog from "./components/Blog.tsx";
import RequireLogin from "./components/RequireLogin.tsx";
import Friends from "./components/Friends.tsx";

import { BrowserRouter, Routes, Route } from 'react-router-dom';
import { Leaderboard } from "./components/Leaderboard.tsx";

const postLoginRoutes: [string, string][] = [
    [homePath, "Home"],
    [blogPath, "Blog"],
    [shopPath, "Shop"],
    [leaderboardPath, "Leaderboard"],
    [chatPath, "Chat"],
    [friendsPath, "Friends"]
];

export default function App() {
    return (
        <BrowserRouter>
            <Routes>
                <Route path={loginPath} element={<LoginForm />} />
                <Route element={<Layout routes={[[loginPath, "Login"]]} />} >
                    <Route path={signupPath} element={<SignUpForm />} />
                </Route>
                <Route element={<RequireLogin />} >
                    <Route element={<Layout routes={postLoginRoutes} />} >
                        <Route path={homePath} element={<Home />} />
                        <Route path={shopPath} element={<Shop />} />
                        <Route path={leaderboardPath} element={<Leaderboard />} />
                        <Route path={blogPath} element={<Blog />} />
                        <Route path={chatPath} element={<Chat />} />
                        <Route path={friendsPath} element={<Friends />} />
                    </Route>
                </Route>
            </Routes>
        </BrowserRouter>
    );
}

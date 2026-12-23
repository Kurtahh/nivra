import { useEffect, useState } from "react";
import type { FormEvent } from "react";
import { Link } from "react-router-dom";
import { Session } from "../classes/Session.ts";
import { skinIcon } from "../classes/ShopApi.ts";
import {
    type Friend,
    type FriendRequests,
    acceptRequest,
    errorMessage,
    loadFriends,
    loadRequests,
    removeFriendship,
    sendRequest,
} from "../classes/FriendsApi.ts";
import { homePath } from "../Paths.ts";
import ProfilePopup from "./ProfilePopup.tsx";

function FriendName({ friend, onOpen }: { friend: Friend; onOpen: (username: string) => void }) {
    return (
        <button
            type="button"
            className="friend-name"
            onClick={() => onOpen(friend.username)}
            aria-label={`Open ${friend.username}'s profile`}
        >
            <span className="avatar" aria-hidden="true">{skinIcon(friend.equippedSkin)}</span>
            <span className="friend-name-text">{friend.username}</span>
        </button>
    );
}

export default function Friends() {
    const session = Session.instance;
    const userId = Number(session.getId());
    const username = String(session.getUsername());
    const isLoggedIn = userId > 0 && username !== "";

    const [friends, setFriends] = useState<Friend[]>([]);
    const [requests, setRequests] = useState<FriendRequests>({ incoming: [], outgoing: [] });
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [notice, setNotice] = useState("");
    const [newName, setNewName] = useState("");
    const [busy, setBusy] = useState(false);
    const [reloadToken, setReloadToken] = useState(0);
    const [profileUsername, setProfileUsername] = useState<string | null>(null);

    useEffect(() => {
        if (!isLoggedIn) {
            return;
        }

        let active = true;

        (async () => {
            try {
                const [friendList, requestList] = await Promise.all([
                    loadFriends(userId),
                    loadRequests(userId),
                ]);
                if (!active) {
                    return;
                }
                setFriends(friendList);
                setRequests(requestList);
                setError("");
            } catch (loadError) {
                if (active) {
                    setError(errorMessage(loadError));
                }
            } finally {
                if (active) {
                    setLoading(false);
                }
            }
        })();

        return () => {
            active = false;
        };
    }, [isLoggedIn, userId, reloadToken]);

    function reload() {
        setReloadToken((token) => token + 1);
    }

    async function run(action: () => Promise<void>, successNotice = "") {
        if (busy) {
            return;
        }

        setBusy(true);
        setError("");
        setNotice("");

        try {
            await action();
            setNotice(successNotice);
            reload();
        } catch (actionError) {
            setError(errorMessage(actionError));
        } finally {
            setBusy(false);
        }
    }

    async function handleAdd(event: FormEvent) {
        event.preventDefault();
        const name = newName.trim();
        if (name === "") {
            return;
        }

        await run(async () => {
            await sendRequest(userId, name);
            setNewName("");
        }, `Request sent to ${name}.`);
    }

    if (!isLoggedIn) {
        return (
            <section className="friends">
                <div className="friends-empty">
                    <h2>Friends</h2>
                    <p className="muted">Log in to add friends.</p>
                    <Link to={homePath}>Back to home</Link>
                </div>
            </section>
        );
    }

    if (loading) {
        return (
            <section className="friends">
                <p className="muted">Loading your friends…</p>
            </section>
        );
    }

    return (
        <section className="friends">
            <header>
                <h2>Friends</h2>
                <p className="muted">Add people by username and see how they are doing.</p>
            </header>

            <form className="friends-add" onSubmit={handleAdd}>
                <input
                    type="text"
                    value={newName}
                    onChange={(e) => setNewName(e.target.value)}
                    placeholder="Username"
                    aria-label="Username of the person to add"
                    maxLength={50}
                />
                <button type="submit" disabled={busy || newName.trim() === ""}>
                    Send request
                </button>
            </form>

            {error && <p role="alert">{error}</p>}
            {notice && <p role="status" className="muted">{notice}</p>}

            {requests.incoming.length > 0 && (
                <div className="friends-block">
                    <h3>Requests for you</h3>
                    <ul className="friends-list">
                        {requests.incoming.map((request) => (
                            <li key={request.friendshipId}>
                                <FriendName friend={request} onOpen={setProfileUsername} />
                                <span className="friends-actions">
                                    <button
                                        type="button"
                                        disabled={busy}
                                        onClick={() =>
                                            run(
                                                () => acceptRequest(userId, request.friendshipId),
                                                `You are now friends with ${request.username}.`
                                            )
                                        }
                                    >
                                        Accept
                                    </button>
                                    <button
                                        type="button"
                                        disabled={busy}
                                        onClick={() =>
                                            run(() => removeFriendship(userId, request.friendshipId))
                                        }
                                    >
                                        Decline
                                    </button>
                                </span>
                            </li>
                        ))}
                    </ul>
                </div>
            )}

            {requests.outgoing.length > 0 && (
                <div className="friends-block">
                    <h3>Waiting for an answer</h3>
                    <ul className="friends-list">
                        {requests.outgoing.map((request) => (
                            <li key={request.friendshipId}>
                                <FriendName friend={request} onOpen={setProfileUsername} />
                                <span className="friends-actions">
                                    <button
                                        type="button"
                                        disabled={busy}
                                        onClick={() =>
                                            run(() => removeFriendship(userId, request.friendshipId))
                                        }
                                    >
                                        Cancel
                                    </button>
                                </span>
                            </li>
                        ))}
                    </ul>
                </div>
            )}

            <div className="friends-block">
                <h3>Your friends ({friends.length})</h3>
                {friends.length === 0 ? (
                    <p className="muted">No friends yet. Send a request above.</p>
                ) : (
                    <ul className="friends-list">
                        {friends.map((friend) => (
                            <li key={friend.friendshipId}>
                                <FriendName friend={friend} onOpen={setProfileUsername} />
                                <span className="friends-actions">
                                    <button
                                        type="button"
                                        disabled={busy}
                                        onClick={() =>
                                            run(() => removeFriendship(userId, friend.friendshipId))
                                        }
                                    >
                                        Remove
                                    </button>
                                </span>
                            </li>
                        ))}
                    </ul>
                )}
            </div>

            {profileUsername !== null && (
                <ProfilePopup
                    username={profileUsername}
                    onClose={() => {
                        setProfileUsername(null);
                        reload();
                    }}
                />
            )}
        </section>
    );
}

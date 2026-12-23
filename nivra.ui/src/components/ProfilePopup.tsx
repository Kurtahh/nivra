import { useCallback, useEffect, useState } from "react";
import { Session } from "../classes/Session.ts";
import { skinIcon } from "../classes/ShopApi.ts";
import {
    type FriendRelation,
    acceptRequest,
    errorMessage,
    loadRelation,
    removeFriendship,
    sendRequest,
} from "../classes/FriendsApi.ts";

type ProfileInfo = {
    createdAt: string;
    accountAge: number;
    stepsToday: number;
    stepsThisMonth: number;
    equippedSkin: string | null;
};

export default function ProfilePopup({ username, onClose }: { username: string; onClose: () => void }) {
    const viewerId = Number(Session.instance.getId());
    const canUseFriends = viewerId > 0 && username !== String(Session.instance.getUsername());

    const [info, setInfo] = useState<ProfileInfo | null>(null);
    const [failed, setFailed] = useState(false);
    const [relation, setRelation] = useState<FriendRelation | null>(null);
    const [friendError, setFriendError] = useState("");
    const [busy, setBusy] = useState(false);

    useEffect(() => {
        async function loadProfile() {
            try {
                const res = await fetch(`http://localhost:5207/api/User/Profile/${encodeURIComponent(username)}`);
                if (!res.ok) throw new Error("Failed to fetch profile");
                // <-- the controller's response (ProfileInfoResponse) arrives here as `info`
                setInfo(await res.json());
            } catch (err) {
                console.error("Error fetching profile: ", err);
                setFailed(true);
            }
        }
        loadProfile();
    }, [username]);

    const refreshRelation = useCallback(async () => {
        if (!canUseFriends) {
            return;
        }
        try {
            setRelation(await loadRelation(viewerId, username));
        } catch (err) {
            console.error("Error fetching friend status: ", err);
        }
    }, [canUseFriends, viewerId, username]);

    useEffect(() => {
        refreshRelation();
    }, [refreshRelation]);

    useEffect(() => {
        const onKeyDown = (e: KeyboardEvent) => {
            if (e.key === "Escape") onClose();
        };
        window.addEventListener("keydown", onKeyDown);
        return () => window.removeEventListener("keydown", onKeyDown);
    }, [onClose]);

    async function act(action: () => Promise<void>) {
        if (busy) {
            return;
        }

        setBusy(true);
        setFriendError("");

        try {
            await action();
            await refreshRelation();
        } catch (err) {
            setFriendError(errorMessage(err));
        } finally {
            setBusy(false);
        }
    }

    const icon = info?.equippedSkin ? skinIcon(info.equippedSkin) : "🏃";
    const friendshipId = relation?.friendshipId ?? null;

    return (
        <div className="profile-backdrop" onClick={onClose}>
            <div
                className="profile-popup"
                role="dialog"
                aria-modal="true"
                aria-label={`${username}'s profile`}
                onClick={(e) => e.stopPropagation()}
            >
                <span className="avatar avatar-large" role="img" aria-label="Profile picture">
                    {icon}
                </span>
                <h2>{username}</h2>

                {failed ? (
                    <p role="alert">Could not load this profile.</p>
                ) : info ? (
                    <dl className="profile-stats">
                        <dt>Account age</dt>
                        <dd>{info.accountAge.toLocaleString()} days</dd>
                        <dt>Steps today</dt>
                        <dd>{info.stepsToday.toLocaleString()}</dd>
                        <dt>Steps past month</dt>
                        <dd>{info.stepsThisMonth.toLocaleString()}</dd>
                    </dl>
                ) : (
                    <p className="muted">Loading...</p>
                )}

                {canUseFriends && relation && (
                    <div className="profile-friend">
                        {relation.status === "none" && (
                            <button
                                type="button"
                                disabled={busy}
                                onClick={() => act(() => sendRequest(viewerId, username))}
                            >
                                Add friend
                            </button>
                        )}
                        {relation.status === "sent" && friendshipId !== null && (
                            <>
                                <span className="muted">Request sent</span>
                                <button
                                    type="button"
                                    disabled={busy}
                                    onClick={() => act(() => removeFriendship(viewerId, friendshipId))}
                                >
                                    Cancel request
                                </button>
                            </>
                        )}
                        {relation.status === "received" && friendshipId !== null && (
                            <>
                                <button
                                    type="button"
                                    disabled={busy}
                                    onClick={() => act(() => acceptRequest(viewerId, friendshipId))}
                                >
                                    Accept request
                                </button>
                                <button
                                    type="button"
                                    disabled={busy}
                                    onClick={() => act(() => removeFriendship(viewerId, friendshipId))}
                                >
                                    Decline
                                </button>
                            </>
                        )}
                        {relation.status === "friends" && friendshipId !== null && (
                            <button
                                type="button"
                                disabled={busy}
                                onClick={() => act(() => removeFriendship(viewerId, friendshipId))}
                            >
                                Remove friend
                            </button>
                        )}
                        {friendError && <p role="alert">{friendError}</p>}
                    </div>
                )}

                <button onClick={onClose}>Close</button>
            </div>
        </div>
    );
}

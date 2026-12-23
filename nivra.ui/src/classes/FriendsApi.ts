const API = "http://localhost:5207/api/Friend";

export type Friend = {
    friendshipId: number;
    userId: number;
    username: string;
    equippedSkin: string;
};

export type FriendRequests = {
    incoming: Friend[];
    outgoing: Friend[];
};

export type FriendStatus = "none" | "sent" | "received" | "friends" | "self";

export type FriendRelation = {
    status: FriendStatus;
    friendshipId: number | null;
};

const DEFAULT_ERROR = "Something went wrong. Please try again.";

async function request<T>(url: string, init?: RequestInit): Promise<T> {
    const res = await fetch(url, init);

    if (!res.ok) {
        let message = DEFAULT_ERROR;
        try {
            const body = await res.json();
            if (body && typeof body.message === "string") {
                message = body.message;
            }
        } catch {
            // the response had no JSON body; keep the default message
        }
        throw new Error(message);
    }

    const text = await res.text();
    return (text ? JSON.parse(text) : undefined) as T;
}

export function errorMessage(error: unknown): string {
    return error instanceof Error ? error.message : DEFAULT_ERROR;
}

export function loadFriends(userId: number): Promise<Friend[]> {
    return request<Friend[]>(`${API}/List/${userId}`);
}

export function loadRequests(userId: number): Promise<FriendRequests> {
    return request<FriendRequests>(`${API}/Requests/${userId}`);
}

export function loadRelation(userId: number, otherUsername: string): Promise<FriendRelation> {
    return request<FriendRelation>(`${API}/Status/${userId}/${encodeURIComponent(otherUsername)}`);
}

export function sendRequest(requesterId: number, addresseeUsername: string): Promise<void> {
    return request<void>(`${API}/SendRequest`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ requesterId, addresseeUsername }),
    });
}

export function acceptRequest(userId: number, friendshipId: number): Promise<void> {
    return request<void>(`${API}/Accept/${userId}/${friendshipId}`, { method: "POST" });
}

// Decline, cancel and unfriend all end up here.
export function removeFriendship(userId: number, friendshipId: number): Promise<void> {
    return request<void>(`${API}/Remove/${userId}/${friendshipId}`, { method: "DELETE" });
}

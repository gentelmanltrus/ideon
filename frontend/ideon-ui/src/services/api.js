const API_URL = "http://localhost:5104/api";
// This file contains functions for interacting with the backend API, including authentication, idea management, comments, ratings, and collaboration requests. It uses the Fetch API to make HTTP requests and handles token storage in localStorage.
export function getToken() {
    return localStorage.getItem("ideon_token");
}//gets the authentication token from localStorage, which is used for making authenticated API requests.

export function saveAuth(auth) {
    localStorage.setItem("ideon_token", auth.token);
    localStorage.setItem("ideon_user", JSON.stringify({
        userId: auth.userId,
        username: auth.username,
        email: auth.email
    }));
}//saves the authentication token and user information to localStorage after a successful login or registration, allowing the application to persist the user's session across page reloads.

export function clearAuth() {
    localStorage.removeItem("ideon_token");
    localStorage.removeItem("ideon_user");
}//clears the authentication token and user information from localStorage, effectively logging the user out of the application.

export function getCurrentUser() {
    const raw = localStorage.getItem("ideon_user");

    if (!raw) {
        return null;
    }

    try {
        return JSON.parse(raw);
    } catch {
        return null;
    }
}

async function request(path, options = {}) {
    const token = getToken();

    const headers = {
        ...(options.body ? { "Content-Type": "application/json" } : {}),
        ...(options.headers || {}),
        ...(token ? { Authorization: `Bearer ${token}` } : {})
    };

    const response = await fetch(`${API_URL}${path}`, {
        ...options,
        headers
    });

    if (response.status === 204) {
        return null;
    }

    if (!response.ok) {
        const errorData = await response.json().catch(() => null);

        if (response.status === 401) {
            clearAuth();
        }

        throw new Error(
            errorData?.message || "Something went wrong."
        );
    }

    const text = await response.text();

    let data = null;

    if (text) {
        try {
            data = JSON.parse(text);
        } catch {
            data = text;
        }
    }

    return data;
}

export async function register(data) {
    return request("/auth/register", {
        method: "POST",
        body: JSON.stringify(data)
    });
}

export async function login(data) {
    return request("/auth/login", {
        method: "POST",
        body: JSON.stringify(data)
    });
}

export async function getMe() {
    return request("/auth/me");
}

export async function getIdeas() {
    return request("/ideas");
}

export async function getIdea(id) {
    return request(`/ideas/${id}`);
}

export async function getIdeaById(id) {
    return getIdea(id);
}

export async function getCategories() {
    return request("/categories");
}

export async function createIdea(data) {
    return request("/ideas", {
        method: "POST",
        body: JSON.stringify(data)
    });
}

export async function updateIdea(id, data) {
    return request(`/ideas/${id}`, {
        method: "PUT",
        body: JSON.stringify(data)
    });
}
export async function getPagedIdeas(page = 1, pageSize = 10, filters = {}) {
    const params = new URLSearchParams({
        page: String(page),
        pageSize: String(pageSize)
    });

    if (filters.search) {
        params.set("search", filters.search);
    }

    if (filters.categoryId !== null && filters.categoryId !== undefined) {
        params.set("categoryId", String(filters.categoryId));
    }

    if (filters.sortBy) {
        params.set("sortBy", filters.sortBy);
    }

    return request(`/ideas/paged?${params.toString()}`);
}

export async function deleteIdea(id) {
    return request(`/ideas/${id}`, {
        method: "DELETE"
    });
}

export async function getComments(ideaId) {
    return request(`/ideas/${ideaId}/comments`);
}

export async function createComment(ideaId, content) {
    return request(`/ideas/${ideaId}/comments`, {
        method: "POST",
        body: JSON.stringify({ content })
    });
}

export async function getRatings(ideaId) {
    return request(`/ideas/${ideaId}/ratings`);
}

export async function createRating(ideaId, data) {
    return request(`/ideas/${ideaId}/ratings`, {
        method: "POST",
        body: JSON.stringify(data)
    });
}
// Retrieves the current user's rating for a specific idea. It makes a GET request to the "/ideas/{ideaId}/ratings/mine" endpoint and returns the response data.
export async function updateMyRating(ideaId, data) {
    return request(`/ideas/${ideaId}/ratings/mine`, {
        method: "PUT",
        body: JSON.stringify(data)
    });
}
// Retrieves the current user's rating for a specific idea. It makes a GET request to the "/ideas/{ideaId}/ratings/mine" endpoint and returns the response data.
export async function createCollaborationRequest(ideaId) {
    return request(`/ideas/${ideaId}/collaboration-requests`, {
        method: "POST",
        body: JSON.stringify({})
    });
}

export async function getMyCollaborationRequests() {
    return request("/collaboration-requests/mine");
}
// Retrieves the list of collaboration requests that the current user has sent to other users. It makes a GET request to the "/collaboration-requests/mine" endpoint and returns the response data.
export async function getIncomingCollaborationRequests() {
    return request("/collaboration-requests/incoming");
}
// Retrieves the list of collaboration requests that the current user has received from other users. It makes a GET request to the "/collaboration-requests/incoming" endpoint and returns the response data.
export async function updateCollaborationRequestStatus(
    requestId,
    status
) {
    return request(`/collaboration-requests/${requestId}/status`, {
        method: "PATCH",
        body: JSON.stringify({ status })
    });
}
// Retrieves the user profile
export async function getUserProfile(username) {
    return request(`/users/${username}`);
}

// Updates the user profile
export async function updateUserProfile({ username, bio }) {
    const updatedUser = await request("/users/me", {
        method: "PUT",
        body: JSON.stringify({ username, bio })
    });

    // Syncs localStorage so the Navbar and current session reflect the new username
    const existingUser = getCurrentUser();
    if (existingUser) {
        localStorage.setItem(
            "ideon_user",
            JSON.stringify({ ...existingUser, ...updatedUser })
        );
    }

    return updatedUser;
}

// Retrieves and sends collaboration meessages
export async function getCollaborationMessages(requestId) {
  return request(`/collaboration-requests/${requestId}/messages`);
}

export async function sendCollaborationMessage(requestId, content) {
  return request(`/collaboration-requests/${requestId}/messages`, {
    method: "POST",
    body: JSON.stringify({ content })
  });
}
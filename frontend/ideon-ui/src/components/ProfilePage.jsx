import { useEffect, useState } from "react";
import { useParams, Link } from "react-router-dom";
import { getUserProfile, getCurrentUser, updateUserProfile, getIncomingCollaborationRequests, getMyCollaborationRequests,
updateCollaborationRequestStatus} from "../services/api";
import CollaborationChat from "../components/CollaborationChat.jsx";
import "../styles/ProfilePage.css";

export default function ProfilePage() {
    const { username } = useParams();
    const currentUser = getCurrentUser();

    const [profileState, setProfileState] = useState({
        username: null,
        profile: null,
        error: null
    });
    const profile = profileState.username === username ? profileState.profile : null;
    const loading = profileState.username !== username;
    const error = loading ? null : profileState.error;

    // Edit state
    const [isEditing, setIsEditing] = useState(false);
    const [editUsername, setEditUsername] = useState("");
    const [editBio, setEditBio] = useState("");
    const [saving, setSaving] = useState(false);
    const [saveError, setSaveError] = useState("");

    const [incomingRequests, setIncomingRequests] = useState([]);
    const [myRequests, setMyRequests] = useState([]);
    const [collabError, setCollabError] = useState("");
    const [busyRequestId, setBusyRequestId] = useState(null);
    const [chatRequest, setChatRequest] = useState(null);

 const isOwnProfile =
        currentUser &&
        profile &&
        currentUser.username.toLowerCase() === profile.username.toLowerCase();

    useEffect(() => {
        let cancelled = false;

        getUserProfile(username)
            .then((data) => {
                if (!cancelled) {
                    setProfileState({ username, profile: data, error: null });
                    setEditUsername(data.username || "");
                    setEditBio(data.bio || "");
                    setIsEditing(false);
                }
            })
            .catch((err) => {
                if (!cancelled) {
                    setProfileState({ username, profile: null, error: err.message });
                    setIsEditing(false);
                }
            });

        return () => {
            cancelled = true;
        };
    }, [username]);

    useEffect(() => {
        if (!isOwnProfile) {
            return;
        }

        let cancelled = false;

        Promise.all([
            getIncomingCollaborationRequests(),
            getMyCollaborationRequests()
        ])
            .then(([incoming, mine]) => {
                if (!cancelled) {
                    setCollabError("");
                    setIncomingRequests(Array.isArray(incoming) ? incoming : []);
                    setMyRequests(Array.isArray(mine) ? mine : []);
                }
            })
            .catch((err) => {
                if (!cancelled) {
                    setCollabError(err.message || "Failed to load collaboration requests.");
                }
            });

        return () => {
            cancelled = true;
        };
    }, [isOwnProfile]);

    async function handleDecision(requestId, status) {
        setCollabError("");
        setBusyRequestId(requestId);

        try {
            const updated = await updateCollaborationRequestStatus(requestId, status);
            setIncomingRequests((current) =>
                current.map((req) =>
                    req.id === requestId
                        ? { ...req, status: updated?.status ?? status }
                        : req
                )
            );
        } catch (err) {
            setCollabError(err.message || "Failed to update request status.");
        } finally {
            setBusyRequestId(null);
        }
    }

    async function handleSave(e) {
        e.preventDefault();
        setSaveError("");

        if (!editUsername.trim()) {
            setSaveError("Username is required.");
            return;
        }

        setSaving(true);
        try {
            const updated = await updateUserProfile({
                username: editUsername.trim(),
                bio: editBio.trim()
            });

            // Navigate to the new profile URL and reload so Navbar updates
            if (updated.username !== profile.username) {
                window.location.href = `/profile/${updated.username}`;
                return;
            }

            setProfileState((current) => ({
                ...current,
                profile: {
                    ...current.profile,
                    username: updated.username,
                    bio: updated.bio
                }
            }));
            setIsEditing(false);
        } catch (err) {
            setSaveError(err.message || "Failed to update profile.");
        } finally {
            setSaving(false);
        }
    }

    if (loading) return <div className="profile-status">Loading profile...</div>;
    if (error) return <div className="profile-status profile-error">{error}</div>;

    return (
        <div className="profile-container">
            <div className="profile-header">
                <div className="author-avatar profile-main-avatar" aria-hidden="true">
                    {(profile.username || "?").charAt(0).toUpperCase()}
                </div>

                {!isEditing ? (
                    <div className="profile-info">
                        <div className="profile-title-row">
                            <h1 className="profile-username">{profile.username}</h1>
                            {isOwnProfile && (
                                <button
                                    type="button"
                                    className="profile-edit-btn"
                                    onClick={() => {
                                        setEditUsername(profile.username);
                                        setEditBio(profile.bio || "");
                                        setSaveError("");
                                        setIsEditing(true);
                                    }}
                                >
                                    Edit Profile
                                </button>
                            )}
                        </div>
                        <p className="profile-bio">
                            {profile.bio || "No bio yet."}
                        </p>
                    </div>
                ) : (
                    <form onSubmit={handleSave} className="profile-edit-form">
                        <div className="profile-form-group">
                            <label htmlFor="edit-username">Username</label>
                            <input
                                id="edit-username"
                                type="text"
                                value={editUsername}
                                onChange={(e) => setEditUsername(e.target.value)}
                                maxLength={30}
                                required
                            />
                        </div>

                        <div className="profile-form-group">
                            <label htmlFor="edit-bio">Bio</label>
                            <textarea
                                id="edit-bio"
                                value={editBio}
                                onChange={(e) => setEditBio(e.target.value)}
                                maxLength={300}
                                rows={3}
                                placeholder="Tell others about yourself..."
                            />
                        </div>

                        {saveError && (
                            <p className="profile-error" style={{ margin: 0 }}>
                                {saveError}
                            </p>
                        )}

                        <div className="profile-edit-actions">
                            <button
                                type="submit"
                                className="profile-save-btn"
                                disabled={saving}
                            >
                                {saving ? "Saving..." : "Save Changes"}
                            </button>
                            <button
                                type="button"
                                className="profile-cancel-btn"
                                onClick={() => setIsEditing(false)}
                                disabled={saving}
                            >
                                Cancel
                            </button>
                        </div>
                    </form>
                )}
            </div>

            {isOwnProfile && (
                <>
                    {collabError && (
                        <p className="profile-error" role="alert">
                            {collabError}
                        </p>
                    )}

                    {/* Incoming Collaboration Requests (for ideas you authored) */}
                    <h2 className="profile-ideas-title">
                        Incoming Collaboration Requests ({incomingRequests.length})
                    </h2>

                    <div className="profile-ideas-grid" style={{ marginBottom: "24px" }}>
                        {incomingRequests.length > 0 ? (
                            incomingRequests.map((req) => (
                                <div
                                    key={req.id}
                                    className="idea-card"
                                    style={{
                                        display: "flex",
                                        justifyContent: "space-between",
                                        alignItems: "center",
                                        gap: "12px",
                                        flexWrap: "wrap"
                                    }}
                                >
                                    <div>
                                        <Link
                                            to={`/profile/${req.username}`}
                                            className="idea-title-link"
                                        >
                                            {req.username}
                                        </Link>{" "}
                                        wants to collaborate on{" "}
                                        <Link
                                            to={`/ideas/${req.ideaId}`}
                                            className="idea-title-link"
                                        >
                                            {req.ideaTitle}
                                        </Link>
                                        <div className="idea-meta" style={{ marginTop: "6px" }}>
                                            <span className="idea-category-badge">
                                                {req.status}
                                            </span>
                                            <span className="idea-date">
                                                Requested on{" "}
                                                {new Date(req.createdAt).toLocaleDateString()}
                                            </span>
                                        </div>
                                    </div>

                                    <div style={{ display: "flex", gap: "8px" }}>
                                        {req.status === "Pending" && (
                                            <>
                                                <button
                                                    type="button"
                                                    className="profile-save-btn"
                                                    disabled={busyRequestId === req.id}
                                                    onClick={() => handleDecision(req.id, "Accepted")}
                                                >
                                                    Accept
                                                </button>
                                                <button
                                                    type="button"
                                                    className="profile-cancel-btn"
                                                    disabled={busyRequestId === req.id}
                                                    onClick={() => handleDecision(req.id, "Rejected")}
                                                >
                                                    Reject
                                                </button>
                                            </>
                                        )}

                                        {req.status === "Accepted" && (
                                            <button
                                                type="button"
                                                className="profile-edit-btn"
                                                onClick={() => setChatRequest(req)}
                                            >
                                                Message
                                            </button>
                                        )}
                                    </div>
                                </div>
                            ))
                        ) : (
                            <div className="profile-empty-state">
                                No incoming collaboration requests yet.
                            </div>
                        )}
                    </div>

                    {/* Sent Collaboration Requests (ideas you applied to) */}
                    <h2 className="profile-ideas-title">
                        My Collaboration Requests ({myRequests.length})
                    </h2>

                    <div className="profile-ideas-grid" style={{ marginBottom: "24px" }}>
                        {myRequests.length > 0 ? (
                            myRequests.map((req) => (
                                <div
                                    key={req.id}
                                    className="idea-card"
                                    style={{
                                        display: "flex",
                                        justifyContent: "space-between",
                                        alignItems: "center",
                                        gap: "12px",
                                        flexWrap: "wrap"
                                    }}
                                >
                                    <div>
                                        <Link
                                            to={`/ideas/${req.ideaId}`}
                                            className="idea-title-link"
                                        >
                                            {req.ideaTitle}
                                        </Link>
                                        <div className="idea-meta" style={{ marginTop: "6px" }}>
                                            <span className="idea-category-badge">
                                                {req.status}
                                            </span>
                                            <span className="idea-date">
                                                Sent on{" "}
                                                {new Date(req.createdAt).toLocaleDateString()}
                                            </span>
                                        </div>
                                    </div>

                                    {req.status === "Accepted" && (
                                        <button
                                            type="button"
                                            className="profile-edit-btn"
                                            onClick={() => setChatRequest(req)}
                                        >
                                            Message Author
                                        </button>
                                    )}
                                </div>
                            ))
                        ) : (
                            <div className="profile-empty-state">
                                You haven't sent any collaboration requests yet.
                            </div>
                        )}
                    </div>
                </>
            )}

            {/* Created ideas */}
            <h2 className="profile-ideas-title">
                Ideas Created by {profile.username} ({profile.ideas.length})
            </h2>

            <div className="profile-ideas-grid">
                {profile.ideas.length > 0 ? (
                    profile.ideas.map((idea) => (
                        <div key={idea.id} className="idea-card">
                            <Link
                                to={`/ideas/${idea.id}`}
                                className="idea-title-link"
                            >
                                {idea.title}
                            </Link>
                            <p className="idea-description">{idea.description}</p>
                            <div className="idea-meta">
                                <span className="idea-category-badge">
                                    {idea.categoryName}
                                </span>
                                <span className="idea-date">
                                    Posted on {new Date(idea.createdAt).toLocaleDateString()}
                                </span>
                            </div>
                        </div>
                    ))
                ) : (
                    <div className="profile-empty-state">
                        This user hasn't posted any ideas yet.
                    </div>
                )}
            </div>

            <CollaborationChat
                request={chatRequest}
                isOpen={Boolean(chatRequest)}
                onClose={() => setChatRequest(null)}
            />
        </div>
    );
}
import React, { useEffect, useState } from "react";
import { useParams, Link } from "react-router-dom";
import { getUserProfile, getCurrentUser, updateUserProfile } from "../services/api";
import "../styles/ProfilePage.css";

export default function ProfilePage() {
    const { username } = useParams();
    const currentUser = getCurrentUser();

    const [profile, setProfile] = useState(null);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(null);

    // Edit state
    const [isEditing, setIsEditing] = useState(false);
    const [editUsername, setEditUsername] = useState("");
    const [editBio, setEditBio] = useState("");
    const [saving, setSaving] = useState(false);
    const [saveError, setSaveError] = useState("");

    const isOwnProfile =
        currentUser &&
        profile &&
        currentUser.username.toLowerCase() === profile.username.toLowerCase();

    useEffect(() => {
        setLoading(true);
        setError(null);
        setIsEditing(false);

        getUserProfile(username)
            .then((data) => {
                setProfile(data);
                setEditUsername(data.username || "");
                setEditBio(data.bio || "");
                setLoading(false);
            })
            .catch((err) => {
                setError(err.message);
                setLoading(false);
            });
    }, [username]);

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

            setProfile((prev) => ({
                ...prev,
                username: updated.username,
                bio: updated.bio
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
        </div>
    );
}
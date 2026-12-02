import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { getCurrentUser, clearAuth, getIncomingCollaborationRequests, getToken } from "../services/api";
import "../styles/Navbar.css";

export default function Navbar() {
  const user = getCurrentUser();
  const navigate = useNavigate();

  const [requests, setRequests] = useState([]);
  const [open, setOpen] = useState(false);

  const token = getToken();
  const pendingRequests = requests.filter((r) => r.status === "Pending");

  useEffect(() => {
    if (!user || !token) {
      setRequests([]);
      setOpen(false);
      return;
    }

    let cancelled = false;

    getIncomingCollaborationRequests()
      .then((data) => {
        if (!cancelled && Array.isArray(data)) {
          setRequests(data);
        }
      })
      .catch(() => {
        if (!cancelled) {
          setRequests([]);
        }
      });

    return () => {
      cancelled = true;
    };
  }, [user?.username, token]);

  const handleLogout = () => {
    clearAuth(); // 
    navigate("/"); 
    window.location.reload(); 
  };

  if (!user) return null; 

return (
    <nav className="navbar">
      <div className="navbar-brand">
        <Link to="/main">Ideon</Link>
      </div>
      <div className="navbar-links">
        <div className="nav-notifications">
          <button
            type="button"
            className="nav-bell-btn"
            aria-label="Collaboration notifications"
            aria-expanded={open}
            onClick={() => setOpen((prev) => !prev)}
          >
            <span>Notifications</span>
            {pendingRequests.length > 0 && (
              <span className="nav-badge">{pendingRequests.length}</span>
            )}
          </button>

          {open && (
            <div
              className="nav-notification-dropdown"
              role="region"
              aria-label="Incoming collaboration requests"
            >
              <div className="nav-notification-header">
                <strong>Collaboration Requests</strong>
              </div>

              {pendingRequests.length === 0 ? (
                <p className="nav-notification-empty">No pending requests.</p>
              ) : (
                <ul className="nav-notification-list">
                  {pendingRequests.map((req) => (
                    <li key={req.id} className="nav-notification-item">
                      <Link
                        to={`/ideas/${req.ideaId}`}
                        onClick={() => setOpen(false)}
                      >
                        <strong>{req.username}</strong> requested to join{" "}
                        <span>{req.ideaTitle}</span>
                      </Link>
                    </li>
                  ))}
                </ul>
              )}
            </div>
          )}
        </div>

        <Link to={`/profile/${user.username}`}>
          My Profile ({user.username})
        </Link>
        <button onClick={handleLogout} className="logout-btn">
          Logout
        </button>
      </div>
    </nav>
  );
}
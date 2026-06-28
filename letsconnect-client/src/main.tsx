import React, { useEffect, useMemo, useState } from "react";
import ReactDOM from "react-dom/client";
import * as signalR from "@microsoft/signalr";
import "./styles.css";

const API_URL = "http://localhost:5000";

type Page = "/login" | "/signup" | "/search" | "/chat";

type AuthResponse = {
  userId: string;
  username: string;
  displayName: string;
  token: string;
  expiresAt: string;
};

type UserSummary = {
  id: string;
  username: string;
  displayName: string;
};

type ConnectionRequest = {
  id: string;
  requester: UserSummary;
  createdAt: string;
};

type Contact = {
  id: string;
  username: string;
  displayName: string;
};

type ChatMessage = {
  id: string;
  senderId: string;
  receiverId: string;
  body: string;
  sentAt: string;
};

async function api<T>(path: string, token?: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`${API_URL}${path}`, {
    ...init,
    headers: {
      "Content-Type": "application/json",
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...(init?.headers ?? {})
    }
  });

  if (!response.ok) {
    const text = await response.text();
    throw new Error(text || response.statusText);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return response.json();
}

function getStoredAuth(): AuthResponse | null {
  const saved = localStorage.getItem("letsconnect.auth");
  return saved ? JSON.parse(saved) : null;
}

function resolvePage(auth: AuthResponse | null): Page {
  const path = window.location.pathname;

  if (path === "/login" || path === "/signup") {
    return auth ? "/search" : path;
  }

  if (path === "/search" || path === "/chat") {
    return auth ? path : "/login";
  }

  return auth ? "/search" : "/login";
}

function App() {
  const [auth, setAuth] = useState<AuthResponse | null>(() => getStoredAuth());
  const [page, setPage] = useState<Page>(() => resolvePage(getStoredAuth()));
  const [query, setQuery] = useState("");
  const [matches, setMatches] = useState<UserSummary[]>([]);
  const [requests, setRequests] = useState<ConnectionRequest[]>([]);
  const [contacts, setContacts] = useState<Contact[]>([]);
  const [activeContact, setActiveContact] = useState<Contact | null>(null);
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [draft, setDraft] = useState("");
  const [status, setStatus] = useState("Ready");

  const hub = useMemo(() => {
    if (!auth) {
      return null;
    }

    return new signalR.HubConnectionBuilder()
      .withUrl(`${API_URL}/hubs/chat?access_token=${encodeURIComponent(auth.token)}`)
      .withAutomaticReconnect()
      .build();
  }, [auth]);

  useEffect(() => {
    const onPopState = () => setPage(resolvePage(auth));
    window.addEventListener("popstate", onPopState);
    return () => window.removeEventListener("popstate", onPopState);
  }, [auth]);

  useEffect(() => {
    const resolvedPage = resolvePage(auth);
    if (window.location.pathname !== resolvedPage) {
      window.history.replaceState({}, "", resolvedPage);
    }

    if (resolvedPage !== page) {
      setPage(resolvedPage);
    }
  }, [auth, page]);

  useEffect(() => {
    if (!auth || !hub) {
      return;
    }

    hub.on("messageReceived", (message: ChatMessage) => {
      setMessages((current) => current.some((item) => item.id === message.id) ? current : [...current, message]);
    });

    hub.start().catch((error) => setStatus(error.message));

    return () => {
      hub.stop();
    };
  }, [auth, hub]);

  useEffect(() => {
    if (!auth) {
      return;
    }

    refreshConnections();
  }, [auth]);

  useEffect(() => {
    if (!auth || !activeContact) {
      setMessages([]);
      return;
    }

    api<ChatMessage[]>(`/api/messages/${activeContact.id}`, auth.token)
      .then(setMessages)
      .catch((error) => setStatus(error.message));
  }, [activeContact, auth]);

  function navigate(nextPage: Page) {
    window.history.pushState({}, "", nextPage);
    setPage(nextPage);
  }

  function handleAuth(response: AuthResponse) {
    localStorage.setItem("letsconnect.auth", JSON.stringify(response));
    setAuth(response);
    setStatus(`Signed in as ${response.username}`);
    navigate("/search");
  }

  function signOut() {
    localStorage.removeItem("letsconnect.auth");
    setAuth(null);
    setActiveContact(null);
    setMessages([]);
    navigate("/login");
  }

  async function searchUsers() {
    if (!auth || query.trim().length < 2) {
      return;
    }

    try {
      const results = await api<UserSummary[]>(`/api/users/search?q=${encodeURIComponent(query)}`, auth.token);
      setMatches(results);
    } catch (error) {
      setStatus(error instanceof Error ? error.message : "Search failed");
    }
  }

  async function sendRequest(receiverId: string) {
    if (!auth) {
      return;
    }

    try {
      await api("/api/connections/requests", auth.token, {
        method: "POST",
        body: JSON.stringify({ receiverId })
      });
      setStatus("Request sent");
    } catch (error) {
      setStatus(error instanceof Error ? error.message : "Request failed");
    }
  }

  async function acceptRequest(requestId: string) {
    if (!auth) {
      return;
    }

    try {
      await api(`/api/connections/requests/${requestId}/accept`, auth.token, { method: "POST" });
      await refreshConnections();
      setStatus("Connection accepted");
    } catch (error) {
      setStatus(error instanceof Error ? error.message : "Accept failed");
    }
  }

  async function refreshConnections() {
    if (!auth) {
      return;
    }

    try {
      const [pending, contactList] = await Promise.all([
        api<ConnectionRequest[]>("/api/connections/requests/pending", auth.token),
        api<Contact[]>("/api/connections", auth.token)
      ]);

      setRequests(pending);
      setContacts(contactList);
    } catch (error) {
      setStatus(error instanceof Error ? error.message : "Could not load connections");
    }
  }

  async function sendMessage(event: React.FormEvent) {
    event.preventDefault();
    if (!hub || !activeContact || !draft.trim()) {
      return;
    }

    try {
      await hub.invoke("SendMessage", { receiverId: activeContact.id, body: draft.trim() });
      setDraft("");
    } catch (error) {
      setStatus(error instanceof Error ? error.message : "Message failed");
    }
  }

  return (
    <main className={page === "/login" || page === "/signup" ? "auth-shell" : "app-shell"}>
      {auth && (
        <AppNav
          auth={auth}
          page={page}
          navigate={navigate}
          signOut={signOut}
          status={status}
        />
      )}

      {page === "/login" && <AuthPage mode="login" navigate={navigate} onAuth={handleAuth} setStatus={setStatus} />}
      {page === "/signup" && <AuthPage mode="signup" navigate={navigate} onAuth={handleAuth} setStatus={setStatus} />}
      {page === "/search" && auth && (
        <SearchPage
          query={query}
          setQuery={setQuery}
          matches={matches}
          requests={requests}
          searchUsers={searchUsers}
          sendRequest={sendRequest}
          acceptRequest={acceptRequest}
          refreshConnections={refreshConnections}
        />
      )}
      {page === "/chat" && auth && (
        <ChatPage
          auth={auth}
          contacts={contacts}
          activeContact={activeContact}
          setActiveContact={setActiveContact}
          messages={messages}
          draft={draft}
          setDraft={setDraft}
          sendMessage={sendMessage}
          refreshConnections={refreshConnections}
        />
      )}
    </main>
  );
}

function AppNav(props: {
  auth: AuthResponse;
  page: Page;
  navigate: (page: Page) => void;
  signOut: () => void;
  status: string;
}) {
  return (
    <aside className="sidebar">
      <div>
        <h1>Let's Connect</h1>
        <p>Private chat with SignalR and encrypted SQL storage.</p>
      </div>

      <nav>
        <button className={props.page === "/search" ? "active" : ""} onClick={() => props.navigate("/search")}>Find People</button>
        <button className={props.page === "/chat" ? "active" : ""} onClick={() => props.navigate("/chat")}>Chat</button>
      </nav>

      <div className="profile">
        <strong>{props.auth.displayName}</strong>
        <span>@{props.auth.username}</span>
        <small>{props.status}</small>
        <button onClick={props.signOut}>Sign out</button>
      </div>
    </aside>
  );
}

function AuthPage(props: {
  mode: "login" | "signup";
  navigate: (page: Page) => void;
  onAuth: (response: AuthResponse) => void;
  setStatus: (status: string) => void;
}) {
  const [username, setUsername] = useState("");
  const [displayName, setDisplayName] = useState("");
  const [password, setPassword] = useState("");

  async function submitAuth(event: React.FormEvent) {
    event.preventDefault();
    const path = props.mode === "signup" ? "/api/auth/signup" : "/api/auth/login";
    const body = props.mode === "signup"
      ? { username, displayName, password }
      : { username, password };

    try {
      const response = await api<AuthResponse>(path, undefined, {
        method: "POST",
        body: JSON.stringify(body)
      });

      props.onAuth(response);
    } catch (error) {
      props.setStatus(error instanceof Error ? error.message : "Authentication failed");
    }
  }

  return (
    <section className="auth-card">
      <div>
        <h1>Let's Connect</h1>
        <p>{props.mode === "signup" ? "Create an account to start connecting." : "Welcome back. Continue to your network."}</p>
      </div>

      <form onSubmit={submitAuth} className="stack">
        <input value={username} onChange={(event) => setUsername(event.target.value)} placeholder="Username" required />
        {props.mode === "signup" && (
          <input value={displayName} onChange={(event) => setDisplayName(event.target.value)} placeholder="Display name" required />
        )}
        <input value={password} onChange={(event) => setPassword(event.target.value)} placeholder="Password" type="password" required />
        <button className="primary">{props.mode === "signup" ? "Create account" : "Login"}</button>
      </form>

      {props.mode === "signup" ? (
        <button className="link-button" onClick={() => props.navigate("/login")}>Already have an account? Login</button>
      ) : (
        <button className="link-button" onClick={() => props.navigate("/signup")}>New here? Create account</button>
      )}
    </section>
  );
}

function SearchPage(props: {
  query: string;
  setQuery: (query: string) => void;
  matches: UserSummary[];
  requests: ConnectionRequest[];
  searchUsers: () => void;
  sendRequest: (receiverId: string) => void;
  acceptRequest: (requestId: string) => void;
  refreshConnections: () => void;
}) {
  return (
    <section className="content-page">
      <header className="page-header">
        <div>
          <h2>Find People</h2>
          <p>Search by username, send requests, and accept incoming invites.</p>
        </div>
        <button onClick={props.refreshConnections}>Refresh</button>
      </header>

      <div className="search-row">
        <input value={props.query} onChange={(event) => props.setQuery(event.target.value)} placeholder="Search username" />
        <button onClick={props.searchUsers}>Search</button>
      </div>

      <div className="two-column">
        <section>
          <h3>Search Results</h3>
          <div className="list">
            {props.matches.length === 0 && <p className="empty">No users searched yet.</p>}
            {props.matches.map((user) => (
              <article key={user.id} className="item">
                <div>
                  <strong>{user.displayName}</strong>
                  <span>@{user.username}</span>
                </div>
                <button onClick={() => props.sendRequest(user.id)}>Request</button>
              </article>
            ))}
          </div>
        </section>

        <section>
          <h3>Pending Requests</h3>
          <div className="list">
            {props.requests.length === 0 && <p className="empty">No pending requests.</p>}
            {props.requests.map((request) => (
              <article key={request.id} className="item">
                <div>
                  <strong>{request.requester.displayName}</strong>
                  <span>@{request.requester.username}</span>
                </div>
                <button onClick={() => props.acceptRequest(request.id)}>Accept</button>
              </article>
            ))}
          </div>
        </section>
      </div>
    </section>
  );
}

function ChatPage(props: {
  auth: AuthResponse;
  contacts: Contact[];
  activeContact: Contact | null;
  setActiveContact: (contact: Contact) => void;
  messages: ChatMessage[];
  draft: string;
  setDraft: (draft: string) => void;
  sendMessage: (event: React.FormEvent) => void;
  refreshConnections: () => void;
}) {
  return (
    <section className="chat-layout">
      <aside className="contacts-panel">
        <div className="page-header compact">
          <div>
            <h2>Chats</h2>
            <p>Accepted connections only.</p>
          </div>
          <button onClick={props.refreshConnections}>Refresh</button>
        </div>

        <div className="list">
          {props.contacts.length === 0 && <p className="empty">No contacts yet. Accept a request first.</p>}
          {props.contacts.map((contact) => (
            <button
              key={contact.id}
              className={props.activeContact?.id === contact.id ? "contact active" : "contact"}
              onClick={() => props.setActiveContact(contact)}
            >
              <strong>{contact.displayName}</strong>
              <span>@{contact.username}</span>
            </button>
          ))}
        </div>
      </aside>

      <section className="conversation">
        <header className="conversation-header">
          <div>
            <h2>{props.activeContact?.displayName ?? "Select a chat"}</h2>
            <p>{props.activeContact ? `@${props.activeContact.username}` : "Choose a contact from the left."}</p>
          </div>
        </header>

        <div className="chat-window">
          {props.messages
            .filter((message) => !props.activeContact || message.senderId === props.activeContact.id || message.receiverId === props.activeContact.id)
            .map((message) => (
              <div key={message.id} className={message.senderId === props.auth.userId ? "bubble mine" : "bubble"}>
                {message.body}
              </div>
            ))}
        </div>

        <form onSubmit={props.sendMessage} className="message-row">
          <input
            value={props.draft}
            onChange={(event) => props.setDraft(event.target.value)}
            placeholder={props.activeContact ? `Message ${props.activeContact.displayName}` : "Select a contact"}
            disabled={!props.activeContact}
          />
          <button disabled={!props.activeContact}>Send</button>
        </form>
      </section>
    </section>
  );
}

ReactDOM.createRoot(document.getElementById("root")!).render(
  <React.StrictMode>
    <App />
  </React.StrictMode>
);

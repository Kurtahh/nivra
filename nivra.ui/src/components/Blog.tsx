import { useEffect, useState, type FormEvent } from "react";
import { Session } from "../classes/Session.ts";
import { skinIcon } from "../classes/ShopApi.ts";
import ProfilePopup from "./ProfilePopup.tsx";
import "./Blog.css";

interface BlogPost {
    id: number;
    title: string;
    content: string;
    category: string;
    createdAt: string;
    userId: number;
    username: string;
    equippedSkin: string;
}

export default function Blog() {
    const [posts, setPosts] = useState<BlogPost[]>([]);
    const [title, setTitle] = useState("");
    const [content, setContent] = useState("");
    const [category, setCategory] = useState("Recipes");
    const [error, setError] = useState("");
    const [selectedCategory, setSelectedCategory] = useState("All");
    const [isLoading, setIsLoading] = useState(true);
    const [loadError, setLoadError] = useState("");
    const [profileUsername, setProfileUsername] = useState<string | null>(null);

    const session = Session.instance;

    const filteredPosts = selectedCategory === "All"
        ? posts
        : posts.filter(post => post.category === selectedCategory);

    async function loadPosts() {
        try {
            const response = await fetch("http://localhost:5207/api/Blog");

            if (!response.ok) {
                throw new Error("Could not load posts.");
            }

            const data = await response.json();
            setPosts(data);
            setLoadError("");
        } catch {
            setLoadError("Could not load blog posts. Please try again.");
        } finally {
            setIsLoading(false);
        }
    }

    useEffect(() => {
        loadPosts();
        
        const interval = setInterval(() => {
            loadPosts();
        }, 5000);

        return () => clearInterval(interval);
    }, []);

    async function handleSubmit(event: FormEvent) {
        event.preventDefault();
        setError("");
        
        if (title.trim() === "" || content.trim() === "") {
            setError("Title and/or content cannot be empty.");
            return;
        }

        try {
            const response = await fetch("http://localhost:5207/api/Blog", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    title: title,
                    content: content,
                    category: category,
                    userId: Number(session.getId())
                })
            });

            if (!response.ok) {
                const message = await response.text();
                setError(message);
                return;
            }

            setTitle("");
            setContent("");
            setCategory("Recipes");

            await loadPosts();
        } catch {
            setError("Could not create the post. Please try again.");
        }
    }

    async function handleDelete(postId: number) {
        const confirmed = window.confirm("Are you sure you want to delete this post?");

        if (!confirmed)
            return;

        try {
            const response = await fetch(
                `http://localhost:5207/api/Blog/${postId}?userId=${Number(session.getId())}`,
                {
                    method: "DELETE"
                }
            );

            if (!response.ok) {
                setError("Could not delete the post.");
                return;
            }

            await loadPosts();
        } catch {
            setError("Could not delete the post. Please try again.");
        }
    }

    return (
        <div className="blog-page">
            <h1>Community Blog</h1>
            <p>Share your experiences, recipes and healthy habits with the Nivra community!</p>

            <h2>Create a post</h2>

            <form className="blog-form" onSubmit={handleSubmit}>
                <div>
                    <label>Title</label>
                    <input
                        type="text"
                        value={title}
                        onChange={event => setTitle(event.target.value)}
                        maxLength={100}
                        required
                    />
                    <p className="character-count">{title.length}/100 characters</p>
                </div>

                <div>
                    <label>Content</label>
                    <textarea
                        value={content}
                        onChange={event => setContent(event.target.value)}
                        maxLength={2500}
                        required
                    />
                    <p className="character-count">{content.length}/2500 characters</p>
                </div>

                <div>
                    <label>Category</label>
                    <select
                        value={category}
                        onChange={event => setCategory(event.target.value)}
                    >
                        <option value="Recipes">Recipes</option>
                        <option value="Fitness">Fitness</option>
                        <option value="Nutrition">Nutrition</option>
                        <option value="HealthyHabits">Healthy Habits</option>
                        <option value="PersonalExperience">Personal Experience</option>
                        <option value="Other">Other</option>
                    </select>
                </div>

                <button type="submit">Publish post</button>
            </form>

            {error && <p className="blog-error">{error}</p>}

            <div className="blog-posts">
                <h2>Latest posts</h2>

                <select
                    className="blog-filter"
                    value={selectedCategory}
                    onChange={event => setSelectedCategory(event.target.value)}
                >
                    <option value="All">All posts</option>
                    <option value="Recipes">Recipes</option>
                    <option value="Fitness">Fitness</option>
                    <option value="Nutrition">Nutrition</option>
                    <option value="HealthyHabits">Healthy Habits</option>
                    <option value="PersonalExperience">Personal Experience</option>
                    <option value="Other">Other</option>
                </select>

                {isLoading ? (
                    <p>Loading posts...</p>
                ) : loadError ? (
                    <p className="blog-error">{loadError}</p>
                ) : filteredPosts.length === 0 ? (
                    <p className="blog-empty">
                        {posts.length === 0
                            ? "No posts yet. Be the first one!"
                            : "No posts in this category yet."}
                    </p>
                ) : (
                    filteredPosts.map(post => (
                        <div className="blog-post" key={post.id}>
                            <h3>{post.title}</h3>
                            <p>{post.content}</p>
                            <p className="blog-category">Category: {post.category}</p>
                            <p className="blog-post-info">
                                By{" "}
                                <button
                                    type="button"
                                    className="blog-author"
                                    onClick={() => setProfileUsername(post.username)}
                                    aria-label={`Open ${post.username}'s profile`}
                                >
                                    <span aria-hidden="true">{skinIcon(post.equippedSkin)}</span>
                                    <span className="blog-author-name">{post.username}</span>
                                </button>
                            </p>
                            <p className="blog-post-info">
                                {new Date(post.createdAt).toLocaleDateString()}
                            </p>

                            {post.userId === Number(session.getId()) && (
                                <button onClick={() => handleDelete(post.id)}>
                                    Delete
                                </button>
                            )}
                        </div>
                    ))
                )}
            </div>

            {profileUsername !== null && (
                <ProfilePopup
                    username={profileUsername}
                    onClose={() => setProfileUsername(null)}
                />
            )}
        </div>
    );
}

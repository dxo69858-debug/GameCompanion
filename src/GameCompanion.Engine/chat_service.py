"""Chat service - conversation management."""
from dataclasses import dataclass, field
from datetime import datetime


@dataclass
class ChatMessage:
    role: str  # "user" | "assistant"
    content: str
    timestamp: str = field(default_factory=lambda: datetime.now().isoformat())


class ChatService:
    def __init__(self):
        self.history: list[ChatMessage] = []
        self.game_context: str = ""

    def send(self, message: str, context: str | None = None) -> str:
        """Send a message, return placeholder reply."""
        if context:
            self.game_context = context

        self.history.append(ChatMessage(role="user", content=message))

        # TODO: 接入 LLM API
        reply = f"[占位回复] 收到: {message[:50]}..."
        self.history.append(ChatMessage(role="assistant", content=reply))
        return reply

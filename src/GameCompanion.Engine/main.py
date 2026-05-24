"""GameCompanion AI Engine - FastAPI server on localhost:18900"""
from fastapi import FastAPI
from pydantic import BaseModel
import uvicorn
from chat_service import ChatService

app = FastAPI(title="GameCompanion Engine")
chat = ChatService()


class ChatRequest(BaseModel):
    message: str
    context: str | None = None


@app.get("/health")
async def health():
    return {"status": "ok"}


@app.post("/chat/send")
async def chat_send(req: ChatRequest):
    reply = chat.send(req.message, req.context)
    return {"reply": reply}


@app.post("/shutdown")
async def shutdown():
    import os
    import signal
    os.kill(os.getpid(), signal.SIGTERM)


if __name__ == "__main__":
    uvicorn.run(app, host="127.0.0.1", port=18900)

DOTNET ?= dotnet

.PHONY: server client clean help

server:
	@echo "Starting event tracking server..."
	@$(DOTNET) run --project Server

client:
	@echo "Starting interactive client..."
	@$(DOTNET) run --project Client

clean:
	@rm -f ripple_events.json
	@echo "Done!"

help:
	@echo "make server  - Start the dummy event server (PORT=3000)"
	@echo "make client  - Run the interactive client"
	@echo "make clean   - Remove the persisted events file"

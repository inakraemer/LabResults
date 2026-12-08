# Shortcuts for running the project. Needs make (usually installed on Mac/Linux; on Windows, see the README).
# The recipes are plain commands, the same ones the README lists.

.PHONY: help run install backend frontend test reset-db

help:
	@echo "make run       install the frontend packages, then start the backend and the frontend"
	@echo "make backend   start only the backend  (http://localhost:5056)"
	@echo "make frontend  start only the frontend (http://localhost:5173)"
	@echo "make test      run the backend tests"
	@echo "make reset-db  delete the database; the next start imports the file again"

# -j2 runs both targets at the same time; Ctrl+C stops both.
run: install
	$(MAKE) -j2 backend frontend

install:
	cd frontend && npm install

backend:
	cd backend && dotnet run

frontend:
	cd frontend && npm run dev

test:
	cd tests/LabResults.Api.Tests && dotnet test

reset-db:
	rm -f backend/labresults.db backend/labresults.db-shm backend/labresults.db-wal

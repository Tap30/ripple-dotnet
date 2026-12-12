DOTNET ?= dotnet
SLN := ripple-dotnet.slnx
CONFIG ?= Release
VERSION ?= 0.0.0-dev

.PHONY: test test-cover test-cover-check fmt fmt-check lint build pack \
	test-map-check test-scripts playground-smoke audit check clean help

# Testing
test:
	@echo "Running tests..."
	$(DOTNET) test --solution $(SLN) -c $(CONFIG)

test-cover:
	@echo "Running tests with coverage..."
	@rm -rf TestResults
	$(DOTNET) test --solution $(SLN) -c $(CONFIG) \
		--results-directory TestResults --results-directory-layout per-module \
		-- --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml

test-cover-check: test-cover
	@echo "Checking coverage gate (100% line coverage)..."
	@./scripts/check-coverage.sh TestResults

# Code quality
fmt:
	@echo "Formatting code..."
	$(DOTNET) format $(SLN)

fmt-check:
	@echo "Checking code formatting..."
	$(DOTNET) format $(SLN) --verify-no-changes

lint:
	@echo "Building with warnings as errors on every target framework..."
	$(DOTNET) build $(SLN) -c $(CONFIG) --no-incremental -p:TreatWarningsAsErrors=true

# Building
build:
	@echo "Building all projects..."
	$(DOTNET) build $(SLN) -c $(CONFIG)

pack:
	@echo "Packing Tapsi.Ripple $(VERSION)..."
	$(DOTNET) pack src/Tapsi.Ripple/Tapsi.Ripple.csproj -c $(CONFIG) -p:Version=$(VERSION) -o artifacts

test-map-check:
	@./scripts/check-test-map.sh

test-scripts:
	@./scripts/test-scripts.sh

playground-smoke:
	@./scripts/playground-smoke.sh

audit:
	@echo "Checking packages for known vulnerabilities..."
	@out="$$(mktemp)"; trap 'rm -f "$$out"' EXIT; \
	if ! $(DOTNET) list $(SLN) package --vulnerable --include-transitive >"$$out" 2>&1; then \
		cat "$$out"; exit 1; \
	fi; \
	cat "$$out"; \
	if grep -q "has the following vulnerable packages" "$$out"; then \
		echo "Vulnerable packages found"; exit 1; \
	fi

# CI checks (same as GitHub Actions)
check: fmt-check lint test-cover-check test-map-check test-scripts build pack playground-smoke audit
	@echo "All checks passed!"

# Cleanup
clean:
	@echo "Cleaning up..."
	$(DOTNET) clean $(SLN) -c $(CONFIG) -v quiet || true
	rm -rf artifacts TestResults
	@echo "Done!"

help:
	@echo "Available commands:"
	@echo ""
	@echo "Testing:"
	@echo "  make test              - Run all tests (net10.0 and net8.0)"
	@echo "  make test-cover        - Run tests and write Cobertura reports"
	@echo "  make test-cover-check  - Fail below 100% line coverage"
	@echo "  make test-map-check    - Verify the TS/Kotlin test map"
	@echo ""
	@echo "Code quality:"
	@echo "  make fmt               - Format all code"
	@echo "  make fmt-check         - Check formatting"
	@echo "  make lint              - Build with warnings as errors"
	@echo "  make audit             - Check packages for known vulnerabilities"
	@echo ""
	@echo "Building:"
	@echo "  make build             - Build all projects"
	@echo "  make pack              - Create the NuGet package (VERSION=x.y.z)"
	@echo "  make playground-smoke  - Run the playground end to end"
	@echo ""
	@echo "CI/CD:"
	@echo "  make check             - Run every CI check (same as GitHub Actions)"
	@echo "  make clean             - Remove build output"

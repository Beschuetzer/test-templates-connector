---
description: 'Repository layout and structure guidelines for various repository types'
applyTo: '**/*'
---

# Repository Layout Instructions

This document provides universal guidance on repository directory structures, folder purposes, organization patterns, and alternative layouts for different use cases. These instructions are applicable across different repository types and technology stacks.

## Understanding Your Repository Type

Before establishing structure, identify your repository's primary purpose:

- **Code Repository**: Application development, libraries, frameworks
- **Documentation Repository**: Technical docs, knowledge bases, wikis
- **Strategy/Planning Repository**: Business planning, architecture documentation
- **Automation Repository**: Scripts, tools, CI/CD configurations
- **Mixed Repository**: Combination of the above

## Standard Directory Structure


### Core Folders

#### `/src/` - Application Source Code
**Purpose**: Main source code for applications, libraries, or frameworks
**Structure**: Organized by domain, feature, or layer (e.g., `Controllers/`, `Models/`, `Services/` for .NET; `components/`, `views/`, `store/` for frontend apps)
**Guidelines**:
- Use clear, domain-driven folder names
- Separate business logic, data access, and presentation layers
- For .NET, use solution folders and namespaces matching domain structure
- For frontend (e.g., VitePress, Vue, React), group by feature or component type
- Include README.md in complex subdirectories


**.NET Example Organizations**:
```
# Vertical Slice Architecture (VSA)
src/
├── Features/
│   ├── Orders/
│   │   ├── CreateOrder.cs
│   │   ├── OrderController.cs
│   │   ├── OrderService.cs
│   │   └── OrderValidator.cs
│   ├── Customers/
│   │   ├── CreateCustomer.cs
│   │   ├── CustomerController.cs
│   │   └── CustomerService.cs
│   └── ...
├── Shared/
│   ├── Infrastructure/
│   ├── Data/
│   └── Extensions/
└── Program.cs

# Service-Oriented Architecture (SOA)
src/
├── Services/
│   ├── OrderService/
│   │   ├── OrderService.cs
│   │   ├── IOrderService.cs
│   │   └── OrderRepository.cs
│   ├── CustomerService/
│   │   ├── CustomerService.cs
│   │   ├── ICustomerService.cs
│   │   └── CustomerRepository.cs
│   └── ...
├── Endpoints/
├── Models/
├── Data/
└── Program.cs

# Frontend Application (Vue/VitePress)
src/
├── components/
├── views/
├── store/
├── router/
└── main.js
```

**Best Practices for .NET VSA & SOA**:
- For VSA, group all files for a feature (commands, queries, controllers, validators) in a single folder under `Features/`.
- For SOA, organize by service domain, with each service having its own folder containing implementation, interface, and related data/repository files.
- Use clear, domain-driven folder and namespace names.
- Keep shared infrastructure, extensions, and cross-cutting concerns in a `Shared/` or `Infrastructure/` folder.
- Prefer file-scoped namespaces and modern C# conventions.
- Document feature/service boundaries in README.md files within each major folder.

**Best Practices**:
- ✅ Keep source code isolated from build outputs and scripts
- ✅ Use consistent naming and folder depth
- ✅ Document folder purpose in README.md
- ❌ Avoid mixing test, build, or generated files in `/src/`

#### `/docs/` - Documentation
**Purpose**: All documentation regardless of repository type  
**Structure**: Organized by content type, domain, or audience  
**Guidelines**:
- Use clear, descriptive folder names
- Keep related documents together
- Use consistent naming conventions (kebab-case or Title Case)
- Include a README.md in complex subdirectories

**Example Organizations**:
```
# By Document Type
docs/
├── architecture/
├── guides/
├── api/
└── tutorials/

# By Domain/Feature
docs/
├── user-management/
├── payment-processing/
├── reporting/
└── infrastructure/

# By Audience
docs/
├── developers/
├── operators/
├── end-users/
└── stakeholders/
```

**Best Practices**:
- ✅ Choose organization that matches your team's needs
- ✅ Use descriptive names relevant to your domain
- ✅ Keep folder depth to 2-3 levels maximum
- ❌ Avoid generic names like "misc" or "other"
- ❌ Don't mix active documents with archived content

#### `/scripts/` - Automation and Utilities
**Purpose**: Build scripts, automation tools, and utilities  
**Structure**: Flat structure with supporting subdirectories for configs  
**Guidelines**:
- Place executable scripts at root level for discoverability
- Use descriptive names indicating purpose
- Include a comprehensive README.md with usage examples
- Store configurations and themes in subdirectories

**Example Organizations**:
```
# Build and Generation Scripts
scripts/
├── build.js
├── test.js
├── deploy.sh
├── setup.ps1
├── README.md
└── configs/

# Domain-Specific Scripts
scripts/
├── database/
├── deployment/
├── testing/
└── utilities/
```

**Best Practices**:
- ✅ Single responsibility per script
- ✅ Consistent naming conventions
- ✅ Include help/usage information
- ✅ Document timeouts and performance expectations
- ❌ Don't mix different purposes in one script
- ❌ Avoid hardcoded paths; use relative paths

#### `/output/` - Generated Artifacts
**Purpose**: Build outputs, generated files, and compilation results  
**Structure**: Mirrors source structure or organized by output type  
**Guidelines**:
- **NEVER commit this directory to version control** (add to .gitignore)
- Structure should match input source locations when applicable
- Scripts should create this directory if it doesn't exist
- Keep generation separate from source for clean version control

**Example Organizations**:
```
# Mirrored Structure
output/
├── docs/                     # Generated from /docs/
├── reports/                  # Generated from /reports/
└── tests/                    # Test outputs

# By Output Type
output/
├── binaries/
├── packages/
├── documentation/
└── artifacts/
```

**Example Organizations**:
```
# Mirrored Structure
output/
├── docs/                     # Generated from /docs/
├── reports/                  # Generated from /reports/
└── tests/                    # Test outputs

# By Output Type
output/
├── binaries/
├── packages/
├── documentation/
└── artifacts/
```

**Best Practices**:
- ✅ Add `/output/` to .gitignore immediately
- ✅ Use predictable structure for CI/CD integration
- ✅ Include generation metadata when useful
- ✅ Clean regularly to avoid disk bloat
- ❌ Never manually edit generated files
- ❌ Don't store source files in output directory

#### `/Examples/` - Reference Implementations
**Purpose**: Sample code, templates, and usage patterns  
**Structure**: Organized by example type or technology  
**Guidelines**:
- Provide complete, working examples
- Include README explaining purpose and usage
- Keep examples simple and focused on one concept
- Update examples when core functionality changes

**Example Organizations**:
```
# By Technology
Examples/
├── api-integration/
├── authentication/
└── data-processing/

# By Use Case
Examples/
├── getting-started/
├── advanced-patterns/
└── common-scenarios/
```

**Best Practices**:
- ✅ Each example should be self-contained and runnable
- ✅ Include both simple and advanced examples
- ✅ Provide clear documentation within each example
- ✅ Use examples as test cases when applicable
- ❌ Don't use examples as production code storage
- ❌ Avoid outdated or non-functional examples

#### `/Projects/` - Active Initiatives
**Purpose**: Active projects, initiatives, or work-in-progress  
**Structure**: Organized by project name, year, or phase  
**Guidelines**:
- Create clear subdirectories for each project
- Use descriptive project names
- Consider archiving completed projects
- Include project-specific documentation and artifacts

**Example Organizations**:
```
# By Year
Projects/
├── 2024/
├── 2025/
└── 2026/

# By Project
Projects/
├── project-alpha/
├── project-beta/
└── project-gamma/

# By Phase
Projects/
├── planning/
├── in-progress/
└── completed/
```

**Best Practices**:
- ✅ Use organization that matches workflow
- ✅ Keep active projects separate from evergreen content
- ✅ Include project status and timeline information
- ✅ Archive completed projects appropriately
- ❌ Don't mix project work with stable documentation
- ❌ Avoid accumulating stale projects

#### `/Experiments/` - Prototypes and R&D
**Purpose**: Experimental work, proof of concepts, and research  
**Structure**: Flexible, based on experiment nature  
**Guidelines**:
- Clearly mark as experimental/unstable
- Include README explaining purpose and status
- Don't depend on experiments in production workflows
- Archive or graduate to main codebase when mature

**Best Practices**:
- ✅ Document experiment goals and hypotheses
- ✅ Track lessons learned and outcomes
- ✅ Isolate dependencies from production code
- ✅ Review regularly and clean up failed experiments
- ❌ Don't use experiments as permanent solutions
- ❌ Avoid accumulating unmaintained experimental code

#### `/tests/` - Test Suites and Validation
**Purpose**: Automated tests, validation scripts, and test fixtures  
**Structure**: Mirrors structure of code being tested  
**Guidelines**:
- Test all critical scripts and workflows
- Include both unit and integration tests
- Provide test fixtures and sample data
- Document test coverage and gaps

**Best Practices**:
- ✅ Test script functionality before deployment
- ✅ Include validation for generated outputs
- ✅ Automate tests in CI/CD pipelines
- ✅ Keep test data realistic but anonymized
- ❌ Don't commit sensitive test data
- ❌ Avoid flaky or time-dependent tests

#### `/workspace/` - Temporary Working Files
**Purpose**: Temporary work-in-progress files not ready for main repository  
**Structure**: Flat or loosely organized  
**Guidelines**:
- Consider adding to .gitignore if truly temporary
- Clean up regularly
- Use for troubleshooting and debugging
- Don't rely on workspace for permanent storage

**Best Practices**:
- ✅ Use for active debugging and troubleshooting
- ✅ Clean up when work is complete
- ✅ Document significant findings before deletion
- ❌ Don't use as permanent storage
- ❌ Avoid committing sensitive debugging information

### Supporting Files

#### `/.github/` - GitHub Configuration
**Purpose**: GitHub-specific configuration and automation  
**Structure**: Standard GitHub layout  
**Contents**:
- `workflows/` - GitHub Actions CI/CD pipelines
- `instructions/` - Copilot and agent instructions
- `ISSUE_TEMPLATE/` - Issue templates
- `pull_request_template.md` - PR template
- `CODEOWNERS` - Code ownership definitions

#### `/package.json` - Node.js Configuration
**Purpose**: NPM package configuration and script definitions  
**Contents**:
- Script definitions for common tasks
- Dependencies for all Node.js tooling
- Version and metadata information

#### `/README.md` - Repository Overview
**Purpose**: Primary documentation for repository usage  
**Contents**:
- Project purpose and goals
- Quick start guide
- Folder structure overview
- Key commands and workflows
- Requirements and setup instructions

## Alternative Layouts for Different Use Cases

### Layout Option 1: Documentation-Only Repository
**Best For**: Pure documentation without automation  
```
# Standard Documentation-Only
repo-root/
├── docs/
│   ├── architecture/
│   ├── processes/
│   ├── policies/
│   ├── guides/
│   └── decisions/
├── assets/
│   ├── images/
│   ├── templates/
│   └── styles/
├── .github/
└── README.md

# VitePress Publishing Variant
repo-root/
├── docs/
│   ├── index.md              # VitePress entry point
│   ├── config.js             # VitePress config (if not in .vitepress/)
│   ├── architecture/
│   ├── guides/
│   ├── admin/
│   └── ...
├── .vitepress/               # VitePress site config, theme, custom scripts
│   ├── config.ts
│   ├── theme/
│   └── ...
├── public/                   # Static assets for publishing (PDFs, images)
├── scripts/                  # Build/deploy scripts (e.g., provision-docset.js)
├── output/                   # Generated site (add to .gitignore)
├── .github/
└── README.md
```

### Layout Option 2: Multi-Project Portfolio Repository
**Best For**: Managing multiple related projects  
```
repo-root/
├── projects/
│   ├── project-alpha/
│   │   ├── docs/
│   │   ├── planning/
│   │   └── deliverables/
│   ├── project-beta/
│   └── project-gamma/
├── shared/
│   ├── templates/
│   ├── standards/
│   └── resources/
├── archive/                  # Completed projects
├── scripts/                  # Cross-project automation
└── README.md
```

### Layout Option 3: Knowledge Base Repository
**Best For**: Wiki-style knowledge management  
```
repo-root/
├── knowledge-base/
│   ├── how-to/              # Procedural guides
│   ├── concepts/            # Conceptual documentation
│   ├── reference/           # Reference materials
│   ├── troubleshooting/     # Problem resolution
│   └── glossary/            # Terms and definitions
├── resources/
│   ├── templates/
│   ├── checklists/
│   └── tools/
├── .vitepress/              # VitePress configuration (if using)
└── README.md
```

### Layout Option 4: Architecture Documentation Repository
**Best For**: Enterprise architecture and technical documentation  
```
repo-root/
├── architecture/
│   ├── business/            # Business architecture
│   ├── application/         # Application architecture
│   ├── data/                # Data architecture
│   ├── technology/          # Technology architecture
│   └── security/            # Security architecture
├── decisions/               # Architecture Decision Records (ADRs)
│   ├── 0001-use-microservices.md
│   ├── 0002-api-gateway-pattern.md
│   └── template.md
├── diagrams/
│   ├── c4/                  # C4 model diagrams
│   ├── sequence/            # Sequence diagrams
│   └── infrastructure/      # Infrastructure diagrams
├── standards/
│   ├── coding/
│   ├── security/
│   └── deployment/
└── scripts/                 # Diagram generation automation
```

### Layout Option 5: Presentation-First Repository
**Best For**: Conference talks, training materials, pitch decks  
```
repo-root/
├── presentations/
│   ├── 2024/
│   │   ├── conference-x/
│   │   ├── training-series/
│   │   └── quarterly-reviews/
│   └── 2025/
├── slide-decks/
│   ├── templates/           # Presentation templates
│   └── themes/              # Custom themes
├── handouts/                # PDF handouts and materials
├── demos/                   # Demo code and examples
├── scripts/
│   ├── pptx-generator.js
│   └── pdf-generator.js
└── output/                  # Generated presentations
```

## Migration and Evolution Patterns

### Transitioning Between Layouts

#### From Flat to Structured
**When**: Repository grows beyond 20-30 files  
**Steps**:
1. Create domain-based folders in `/docs/`
2. Group related documents
3. Update internal links
4. Update automation scripts to reflect new structure
5. Archive old structure in git history

#### Adding Automation
**When**: Manual generation becomes time-consuming  
**Steps**:
1. Create `/scripts/` directory
2. Add package.json with dependencies
3. Implement generation scripts
4. Create `/output/` and add to .gitignore
5. Document usage in scripts/README.md
6. Update main README.md with script usage

#### Splitting Large Repository
**When**: Single repository contains multiple concerns  
**Steps**:
1. Identify distinct domains or projects
2. Create new repositories for each domain
3. Use git filter-branch to preserve history
4. Update cross-references and links
5. Archive or remove moved content from original repo

## Folder Organization Best Practices

### Naming Conventions
- **Folders**: Use kebab-case (`digital-strategy`) or Title Case (`Digital Strategy`) consistently
- **Files**: Use kebab-case for markdown files (`customer-journey.md`)
- **Scripts**: Use kebab-case with purpose suffix (`pdf-generator.js`)
- **Generated outputs**: Match source naming with format suffix (`document-name.pdf`)

### Depth and Complexity
- **Maximum depth**: Aim for 3 levels, avoid deeper than 4
- **Files per folder**: Target 5-15 files per folder
- **Folder granularity**: Balance specificity with usability

### Documentation Requirements
- **Every major folder**: Include README.md explaining purpose
- **Scripts folder**: Comprehensive usage documentation
- **Examples folder**: Working examples with explanations
- **Projects folder**: Status and timeline information

### .gitignore Patterns
Essential exclusions:
```
# Generated outputs
/output/
/dist/
/build/

# Dependencies
node_modules/
vendor/

# Environment files
.env
.env.local

# Editor files
.vscode/
.idea/
*.swp

# OS files
.DS_Store
Thumbs.db

# Temporary files
/workspace/
*.tmp
*.log
```

## Validation and Maintenance

### Regular Review Tasks
- **Quarterly**: Review folder structure for relevance
- **Monthly**: Clean up temporary and workspace files
- **Weekly**: Verify automation scripts work correctly
- **Continuous**: Update documentation when structure changes

### Health Indicators
✅ **Healthy Repository**:
- Clear folder purposes
- Consistent naming conventions
- Up-to-date documentation
- Working automation scripts
- Regular cleanup of temporary files

⚠️ **Needs Attention**:
- Deeply nested folder structures (>4 levels)
- Folders with >20 files
- Outdated or missing documentation
- Accumulation of experimental code
- Broken automation scripts

## Summary

The repository layout should:
1. **Reflect the organization's needs** - Structure follows purpose
2. **Support automation** - Enable efficient document generation
3. **Scale gracefully** - Accommodate growth without reorganization
4. **Maintain clarity** - New contributors understand structure quickly
5. **Facilitate maintenance** - Regular cleanup is straightforward

Choose the layout pattern that best matches your use case, and evolve it incrementally as needs change.

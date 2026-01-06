# Music Player PC Branding Guidelines

This document outlines the visual identity and branding guidelines for Music Player PC.

## Logo Usage

### Primary Logo
The primary logo consists of the icon and wordmark together. This is the preferred version for most applications.

![Primary Logo](logos/logo-full.svg)

**Usage:**
- Use on light backgrounds
- Maintain minimum clear space of 1x the icon height on all sides
- Minimum size: 120px width for digital, 1 inch for print

### Icon Only
Use the icon-only version when space is limited or when the wordmark is displayed separately.

![Icon Logo](logos/logo-icon.svg)

**Usage:**
- App icons and favicons
- Social media profile pictures
- Small UI elements
- Minimum size: 16px for digital

### Monochrome Version
Use the monochrome version when color reproduction is limited or for single-color applications.

![Monochrome Logo](logos/logo-mono.svg)

**Usage:**
- Single-color printing
- Embossing or engraving
- Watermarks
- When brand colors cannot be reproduced accurately

## Color Palette

### Primary Colors
- **Primary Blue**: `#6366f1` - Main brand color for buttons, links, and primary actions
- **Primary Purple**: `#8b5cf6` - Secondary brand color for gradients and accents
- **Accent Cyan**: `#06b6d4` - Highlight color for interactive elements

### Neutral Colors
- **Text Primary**: `#1e293b` - Main text color (light theme)
- **Text Secondary**: `#64748b` - Secondary text color
- **Background Light**: `#f8fafc` - Light theme background
- **Background Dark**: `#0f172a` - Dark theme background

### Semantic Colors
- **Success**: `#10b981` - Success states and positive actions
- **Warning**: `#f59e0b` - Warning states and caution
- **Error**: `#ef4444` - Error states and destructive actions
- **Info**: `#3b82f6` - Informational content

## Typography

### Primary Font: Inter
- **Usage**: All English text, UI elements, and body content
- **Weights**: Light (300), Regular (400), Medium (500), Semibold (600), Bold (700)
- **Fallback**: `-apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif`

### Persian Font: Vazirmatn
- **Usage**: All Persian/Farsi text content
- **Weights**: Regular (400), Medium (500), Bold (700)
- **Fallback**: `'Segoe UI', Tahoma, Arial, sans-serif`

### Font Scale
- **Heading 1**: 3rem (48px) - Page titles
- **Heading 2**: 2.25rem (36px) - Section titles
- **Heading 3**: 1.875rem (30px) - Subsection titles
- **Heading 4**: 1.5rem (24px) - Component titles
- **Body Large**: 1.125rem (18px) - Important body text
- **Body**: 1rem (16px) - Default body text
- **Body Small**: 0.875rem (14px) - Secondary text
- **Caption**: 0.75rem (12px) - Captions and labels

## Spacing System

Use the 4px base unit system for consistent spacing:

- **4px** (0.25rem) - Tight spacing
- **8px** (0.5rem) - Small spacing
- **16px** (1rem) - Medium spacing
- **24px** (1.5rem) - Large spacing
- **32px** (2rem) - Extra large spacing
- **48px** (3rem) - Section spacing
- **64px** (4rem) - Page spacing

## Logo Don'ts

### ❌ Incorrect Usage

1. **Don't change colors** - Never alter the brand colors or use unauthorized color combinations
2. **Don't distort** - Never stretch, skew, or disproportionately scale the logo
3. **Don't add effects** - No drop shadows, outlines, or other visual effects
4. **Don't use on busy backgrounds** - Ensure sufficient contrast and readability
5. **Don't place too close to other elements** - Maintain minimum clear space
6. **Don't use low-resolution versions** - Always use vector formats when possible

### ✅ Correct Usage

1. **Maintain proportions** - Always scale proportionally
2. **Use approved colors** - Stick to the defined color palette
3. **Ensure readability** - Provide sufficient contrast with background
4. **Respect clear space** - Maintain minimum spacing around logo
5. **Use appropriate version** - Choose the right logo variant for the context

## Application Examples

### Website Header
```html
<img src="logo-full.svg" alt="Music Player PC" width="200" height="60">
```

### App Icon (Windows)
- Use `logo-icon.svg` at 256x256px
- Export as PNG for MSIX package
- Ensure proper padding for Windows icon guidelines

### Favicon
- Use `logo-icon.svg` at 32x32px
- Export as ICO format for browser compatibility

### Social Media
- **Profile Picture**: Use icon-only version
- **Cover Photo**: Use full logo with brand gradient background
- **Posts**: Maintain brand colors and typography

## File Formats

### Vector Formats (Preferred)
- **SVG**: Web usage, scalable applications
- **AI/EPS**: Print and professional design work

### Raster Formats
- **PNG**: Transparent backgrounds, web usage
- **JPG**: Photography, solid backgrounds
- **ICO**: Favicons and Windows icons

### Recommended Sizes
- **Favicon**: 16x16, 32x32, 48x48px
- **App Icons**: 44x44, 50x50, 150x150, 256x256px
- **Social Media**: 400x400px (profile), 1200x630px (cover)
- **Print**: 300 DPI minimum resolution

## Brand Voice

### Tone
- **Professional** yet **approachable**
- **Modern** and **innovative**
- **User-focused** and **helpful**
- **Clear** and **concise**

### Language Guidelines
- Use active voice
- Keep sentences concise
- Avoid technical jargon when possible
- Be inclusive and accessible
- Maintain consistency across all communications

## Implementation

### CSS Variables
Use the provided design system CSS variables for consistent implementation:

```css
/* Primary brand color */
color: var(--color-primary-500);

/* Brand gradient */
background: var(--gradient-primary);

/* Typography */
font-family: var(--font-family-primary);
font-size: var(--font-size-lg);
```

### Design Tokens
Reference the `design-tokens.json` file for programmatic access to brand values in design tools and development frameworks.

## Contact

For questions about brand usage or to request additional assets, please contact the project maintainers through GitHub Issues or Discussions.

---

**Last Updated**: December 2024  
**Version**: 1.0
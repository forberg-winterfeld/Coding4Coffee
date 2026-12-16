# Copilot Answer Collection

Use this document to record confirmed answers to recurring questions about this project, so they do not need to be asked again.

## Questions and answers

Add an entry for each confirmed answer. Keep answers concise and update or remove them when they become outdated.

### How should package versions be chosen or incremented?
Use the project's `Major.Minor.Micro` versioning policy:

- **Major**: Remove or add target frameworks, or make other breaking changes.
- **Minor**: Add substantial functionality, such as new features or controls, without breaking existing behavior.
- **Micro**: Primarily bug fixes or package/infrastructure changes, such as updating package metadata.

For pre-release packages, keep the same rules for choosing the numeric version and append the appropriate pre-release suffix (for example, `-preview.1`). When in doubt, inspect the changes since the last release and choose the smallest increment that accurately communicates their impact; don't ask for a version choice if the changes fit these rules.

<!-- Template:
### Question
Answer: Confirmed answer
-->

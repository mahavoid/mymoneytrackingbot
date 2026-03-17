## Architecture Decision Record

### Message Parsing Implementation

Message parsing will be implemented as a simple local `RegexMessageParser` class within the Bot layer, rather than as a shared service in the Infrastructure layer. 
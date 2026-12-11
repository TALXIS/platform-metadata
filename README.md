# TALXIS Platform Metadata

The Dataverse solution framework as a library, on your own machine.

A Dataverse solution is a set of declarative facts: entities, attributes, forms, views, app modules, security roles,
plug-in steps. This library reads those facts from the source files in source control, checks them and writes them
back. It needs no environment, no sign-in and no network. It is the kernel shared by the
[TALXIS CLI](https://github.com/TALXIS/cli), the [build SDK](https://github.com/TALXIS/sdk) and the
[templates](https://github.com/TALXIS/templates).

## Try it

Check a solution from the command line:

```bash
dotnet tool install --global TALXIS.CLI
txc workspace validate src/Solutions.Sales
```

## Contributing

Read [docs/design/README.md](docs/design/README.md) and [docs/code-rules.md](docs/code-rules.md) first, then
[CONTRIBUTING.md](CONTRIBUTING.md).

## License

[MIT](LICENSE)

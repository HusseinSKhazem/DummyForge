FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY DummyForge.Web.csproj ./
RUN dotnet restore
COPY . ./
RUN dotnet publish -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN mkdir -p /data && chown 1000:1000 /data
USER 1000:1000
ENV ASPNETCORE_URLS=http://+:8080
ENV ConnectionStrings__Default="Data Source=/data/dummyforge.db"
EXPOSE 8080
COPY --from=build /app ./
VOLUME ["/data"]
ENTRYPOINT ["dotnet", "DummyForge.Web.dll"]

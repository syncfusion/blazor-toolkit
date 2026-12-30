# Blazor Toolkit sample browser on Cloudflare Containers.
# The build context holds app/, the output of the linux-x64 publish (see the deploy workflow).
#
# "-extra" includes ICU and time zones. The samples switch between en, ar-AE, de-DE, fr-CH
# and zh-CN, which the plain chiseled image (globalization-invariant) would break.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra

WORKDIR /app
COPY app/ .

ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true \
    PathBase=/blazor-toolkit \
    DOTNET_gcServer=0

EXPOSE 8080
ENTRYPOINT ["dotnet", "Blazor.Toolkit.Samples.dll"]

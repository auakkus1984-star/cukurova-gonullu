FROM mcr.microsoft.com/dotnet/sdk:8.0 AS derle
WORKDIR /src
COPY CukurovaGonullu.Api/CukurovaGonullu.Api.csproj CukurovaGonullu.Api/
RUN dotnet restore CukurovaGonullu.Api/CukurovaGonullu.Api.csproj
COPY CukurovaGonullu.Api/ CukurovaGonullu.Api/
RUN dotnet publish CukurovaGonullu.Api/CukurovaGonullu.Api.csproj -c Release -o /yayin /p:UseAppHost=false
# iPhone sürümünde kamerayla barkod okuma için ZXing (sabit sürüm, kendi sunucumuzdan sunulur)
ADD https://cdn.jsdelivr.net/npm/@zxing/library@0.21.3/umd/index.min.js /yayin/wwwroot/uygulama/zxing.min.js
RUN chmod 644 /yayin/wwwroot/uygulama/zxing.min.js

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 \
    TZ=Europe/Istanbul
RUN mkdir -p /data/medya && chown -R app:app /data
COPY --from=derle /yayin .
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "CukurovaGonullu.Api.dll"]

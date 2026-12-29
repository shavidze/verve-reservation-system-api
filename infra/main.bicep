// Javshani-ის Azure ინფრასტრუქტურა: SQL Server + კატალოგის ბაზა, App Service (Linux, .NET 10).
// ორგანიზაციების ბაზებს თვითონ აპი ქმნის (`tenant create`), Tenancy:NewDatabaseOptions-ით.
//
//   az group create -n javshani -l polandcentral
//   az deployment group create -g javshani -f infra/main.bicep -p frontendOrigins='["https://app.example.ge"]'
//
// SQL-ის და JWT-ის საიდუმლოებები ავტომატურად გენერირდება და მხოლოდ App Service-ის პარამეტრებში ინახება.
// ყურადღება: ხელახლა გაშვება ახალ საიდუმლოებებს აგენერირებს (მომხმარებლებს ხელახლა მოუწევთ შესვლა),
// თუ sqlAdminPassword/jwtSecret-ს პარამეტრად არ გადასცემთ.

@description('რესურსების სახელის საწყისი. Web App-ის მისამართი: <prefix>-api.azurewebsites.net')
param prefix string = 'javshani'

param location string = resourceGroup().location

@description('ფრონტენდის მისამართი(ები) CORS-ისთვის, მაგ. https://app.javshani.ge')
param frontendOrigins array = []

@description('true: ორგანიზაციების ბაზები ერთ elastic pool-ში (რამდენიმე კლინიკიდან ღირს). false: თითო ბაზა Basic ტარიფზე.')
param useElasticPool bool = false

@description('App Service-ის ტარიფი')
param appServiceSku string = 'B1'

param sqlAdminLogin string = 'javshaniadmin'

@secure()
param sqlAdminPassword string = '${newGuid()}Aa1!'

@secure()
param jwtSecret string = '${newGuid()}${newGuid()}'

@secure()
param smsOfficeApiKey string = ''

param smsSender string = ''

@description('EHR relay in Georgia as host:port, see README section 4. Empty means a direct connection.')
param ehrRelay string = ''

var suffix = uniqueString(resourceGroup().id)
var sqlServerName = '${prefix}-sql-${suffix}'
var webAppName = '${prefix}-api-${suffix}'
var poolName = '${prefix}-pool'
var catalogDbName = '${prefix}-catalog'
var sqlHost = '${sqlServerName}${environment().suffixes.sqlServerHostname}'
var corsSettings = [for (origin, i) in frontendOrigins: {
  name: 'AllowedOrigins__${i}'
  value: origin
}]
var connectionTail = 'Persist Security Info=False;User ID=${sqlAdminLogin};Password=${sqlAdminPassword};MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;'

resource sqlServer 'Microsoft.Sql/servers@2021-11-01' = {
  name: sqlServerName
  location: location
  properties: {
    administratorLogin: sqlAdminLogin
    administratorLoginPassword: sqlAdminPassword
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
  }
}

// მხოლოდ Azure-ის სერვისებიდან (App Service). საკუთარი IP-ს დამატება საჭიროებისამებრ, პორტალიდან.
resource allowAzure 'Microsoft.Sql/servers/firewallRules@2021-11-01' = {
  parent: sqlServer
  name: 'AllowAllWindowsAzureIps'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

resource pool 'Microsoft.Sql/servers/elasticPools@2021-11-01' = if (useElasticPool) {
  parent: sqlServer
  name: poolName
  location: location
  sku: {
    name: 'BasicPool'
    tier: 'Basic'
    capacity: 50
  }
  properties: {
    perDatabaseSettings: {
      minCapacity: 0
      maxCapacity: 5
    }
  }
}

resource catalogDb 'Microsoft.Sql/servers/databases@2021-11-01' = {
  parent: sqlServer
  name: catalogDbName
  location: location
  sku: useElasticPool ? {
    name: 'ElasticPool'
    tier: 'Basic'
  } : {
    name: 'Basic'
    tier: 'Basic'
  }
  properties: {
    elasticPoolId: useElasticPool ? pool.id : null
    collation: 'SQL_Latin1_General_CP1_CI_AS'
  }
}

resource plan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: '${prefix}-plan'
  location: location
  kind: 'linux'
  sku: {
    name: appServiceSku
  }
  properties: {
    reserved: true
  }
}

resource webApp 'Microsoft.Web/sites@2023-12-01' = {
  name: webAppName
  location: location
  kind: 'app,linux'
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      alwaysOn: appServiceSku != 'F1'
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      healthCheckPath: '/health'
      appSettings: concat([
        { name: 'ASPNETCORE_ENVIRONMENT', value: 'Production' }
        { name: 'TZ', value: 'Asia/Tbilisi' }
        { name: 'ConnectionStrings__Catalog', value: 'Server=tcp:${sqlHost},1433;Initial Catalog=${catalogDbName};${connectionTail}' }
        { name: 'Tenancy__TenantConnectionTemplate', value: 'Server=tcp:${sqlHost},1433;Initial Catalog={database};${connectionTail}' }
        { name: 'Tenancy__NewDatabaseOptions', value: useElasticPool ? '(SERVICE_OBJECTIVE = ELASTIC_POOL(name = [${poolName}]))' : '(EDITION = \'Basic\', SERVICE_OBJECTIVE = \'Basic\')' }
        { name: 'Jwt__SecretKey', value: jwtSecret }
        { name: 'SmsOffice__ApiKey', value: smsOfficeApiKey }
        { name: 'SmsOffice__Sender', value: smsSender }
        { name: 'Ehr__Relay', value: ehrRelay }
      ], corsSettings)
    }
  }
}

// GitHub Actions-ის deploy publish profile-ით მუშაობს, ამიტომ SCM basic auth ჩართულია
resource scmBasicAuth 'Microsoft.Web/sites/basicPublishingCredentialsPolicies@2023-12-01' = {
  parent: webApp
  name: 'scm'
  properties: {
    allow: true
  }
}

output webAppName string = webApp.name
output apiUrl string = 'https://${webApp.properties.defaultHostName}'
output sqlServer string = sqlHost
